# HR Ending and NPC Architecture

[中文](../../zh/00_%E9%A1%B9%E7%9B%AE%E6%80%BB%E8%A7%88/HR%E7%BB%93%E5%B0%BE%E4%B8%8ENPC%E5%8A%9F%E8%83%BD%E6%9E%B6%E6%9E%84%E8%AF%B4%E6%98%8E.md) · **English**

## Roles and Service Scope

Nick handles the onboarding check. Concept and product-design mentors provide teaching and immediate feedback. Marry reviews stage results and grants technical sign-off. Sofia handles certificates in HR. NPC dialogue and decisions come from Yarn and game rules, not freely generated runtime chat.

HR provides four optional concept-module certificates and one final internship certificate. Entering HR, asking about requirements, collecting module certificates, and returning to the hall do not add scores, badges, or internship days, or override the current story. Only actively selecting an eligible final certificate plays the ending and sets the final-completion guidance.

## Scene Relationships

| Scene/object | Responsibility |
|---|---|
| `GameScene/EnterHRDepartmentTrigger` | Enters HRDepartment through `SceneControl`. With `enforceBadgeGate = false`, players without eligibility may enter to ask questions; remaining Badge 10 parameters do not restrict admission. |
| `Room1/DialogueTrigger` and `Dialogue/dialogue1` | Nick's onboarding knowledge check. |
| `ResultTrigger` in Room1, GameScene2, and GameSceneProject | Marry handles onboarding, concept, and product-design results respectively; progression enables only the full trigger object for the current stage. |
| `HRDepartment/Sofia` | Reception, explanations of certificate requirements, and award dialogue. |
| `HRCertificateServicesPanel/ServicesCard` | Native Unity UI listing eligibility and collection status for the four modules, with access to the final certificate and return to the hall. |
| `CompletionCertificatePanel/CertificateCard` | Shared certificate card displaying the name, title, body, signature, and module badge, with Save PDF, return-to-list, and return-to-hall actions. |

[Story and Learning Flow](story-and-learning-flow.md) defines Marry's stages, first pending results, revision, and calendar rules. After final technical sign-off on Day 10, `ProductDesignResult.yarn` highlights the project area's `ExitTrigger` and registers blinking for the HR entrance in the main hall. It does not invoke an end-of-day transition.

## Reception and Certificate Flow

```mermaid
flowchart TD
    A[Enter HR and wait for save restoration] --> B[Sofia reception]
    B --> C{Any certificate eligibility in this slot?}
    C -->|No| D[Ask about module or final requirements or return to hall]
    C -->|Yes| E{Player chooses to view?}
    E -->|Come back later| F[Return to hall]
    E -->|View| G[Certificate list]
    G --> H[Select an eligible module]
    H --> I{Already collected?}
    I -->|No| J[After module dialogue recheck eligibility and record collection]
    I -->|Yes| K[View certificate directly]
    J --> K
    G --> L{Final certificate selected and Badge 10 eligible?}
    L -->|Yes| M[Final review dialogue and internship certificate]
    L -->|No| N[Explain missing final technical approval]
    K --> G
    M --> G
```

With no eligibility, the system does not open an empty list. Even when eligible, it first waits for the player to choose `Let's take a look.`. `HR_AccessDenied` specifically explains that the final certificate requires Marry's approval of the final report. It offers a return to the module list only when module eligibility exists; otherwise, the player can only return to the hall.

The four module eligibilities map to `mechatronics:2`, `iot:3`, `cps:4`, and `big_data:5`; the final certificate maps to Badge 10. Module certificates state that the player completed training and received sign-off, without claiming complete mastery of every skill. A low-scoring replay after historical sign-off still permits collection. The four modules are independent and do not require the final certificate first; players may return after completion to collect or view them again. See [HR Badge Fallback](hr-badge-fallback.md) for eligibility sources.

The first Collect action must finish Sofia's module dialogue and pass `showDelay`. Before display, the controller rechecks the slot and eligibility; it shows the card only after successfully writing the collection record. Merely opening the list or leaving dialogue early does not count as collection. Collected items show View and reopen directly. PDF export is optional, and cancelling a save does not undo collection.

## Runtime Collaboration

| File | Responsibility and key boundaries |
|---|---|
| `Assets/Scripts/Dialogue/Runtime/AutoStartDialogueOnSceneLoad.cs` | HR enables `waitForSaveRestore` and starts `HR_Reception` after restoration; other scenes may retain their default startup timing. |
| `Assets/Scripts/UI/Ending/HREndingCertificateController.cs` | Reception actions, certificate selection, eligibility revalidation, cross-slot cancellation, card content, display animation, and PDF export. |
| `Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs` | Queries historical sign-off eligibility from runtime and the current slot. |
| `Assets/Scripts/SaveSystem/ModuleCertificateClaimsPersistence.cs` | Stores first collection times, rejecting ineligible or stale-slot requests and attempts to overwrite corrupt records. |
| `Assets/Scripts/Dialogue/Runtime/ChangeDialoguePosition.cs` | Positions the You / Sofia dialogue box according to `SetDialogueSpeaker`. |
| `Assets/Scripts/UI/Export/ScreenshotPdfExporter.cs` | Writes a screenshot of the certificate card to PDF; the controller temporarily hides action buttons. |
| `Assets/Scripts/Audio/DialogueTtsController.cs` | Plays and caches Yarn speech using character voice profiles. |

`Awake` caches the scene's original final-certificate title, body, recognition, and scale, then hides the card and list at runtime. Module certificates temporarily replace the content. Switching back to the final certificate restores the cache and hides the module badge, preserving scene editability.

`hr_open_certificates` and `hr_return_to_office` only register reception actions. `OnDialogueComplete` retrieves and clears the action before executing it once. An ordinary dialogue-completion event does not change UI without a request or explicit certificate selection. When the same slot lacks eligibility and reception/requirements dialogue is still running, `ShowServices` retains the existing dialogue and options rather than forcing a replay.

Switching the active slot immediately hides old UI and clears the selection and queued actions. Reception/requirements dialogue is allowed to finish its original `DialogueTask`, while old requests are ignored; other certificate dialogue waits for `Stop()` to finish. The controller then waits for the new slot to restore before restarting reception, preventing reuse of old eligibility, names, or collection actions. Certificate switching is blocked during export.

Collection records reside in the current slot's `module_certificate_claims.json`; they do not replace learning results or sign-offs. See [Save and Load](../12-configuration-and-data/save-and-load.md) for schema, atomic writes, backups, and corruption protection.

## Yarn and Content Configuration

The main dialogue file is `Assets/Yarn/ProductDesignResult/HREnding.yarn`:

| Node/command | Purpose |
|---|---|
| `HR_Reception` / `hr_prepare_reception` | Updates `$hrHasCertificates`, `$hrHasModuleCertificates`, and `$hrHasFinalCertificate`, then receives the player. |
| `HR_ModuleCertificate` | Reads the controller-provided `$hrModuleCertificateName` and completes the award dialogue for the current module. |
| `HR_FinalReview` | After an eligible, explicit selection, reviews onboarding, concept learning, and the complete design project while retaining final-completion guidance. |
| `HR_AccessDenied` | Explains final technical approval requirements without assigning the final project to early-stage players. |

The four `HRModuleCertificateOption` entries store moduleId, displayName, Badge number, body text, badge, and button references in the Inspector. The existing card holds the final-certificate text. The name comes from `PlayerAvatarProfile.PlayerDisplayName`; `SelectedAvatarName` identifies the avatar preset's voice, so changing the display name does not change the player's voice.

The module-name sentence uses `line:tts_hr_module_certificate`. `Assets/Editor/HRCertificateSpeechCatalog.cs` expands lines from saved scene displayName values and the Yarn template. Changing a name or body requires re-exporting the relevant speech. See [Fixed Speech Cache](../13-audio-and-tts/cloud-speech-cache.md) and [Kokoro Offline Speech](../13-audio-and-tts/kokoro-offline-speech.md) for cache operations.

## Character Resources and Editor Tools

| Character | Current resource |
|---|---|
| Nick | The `nickandplayer-Photoroom_1` slice of `Assets/bigfiguresPictures/nickandplayer-Photoroom.png`. |
| Marry | `Assets/Resources/Avatars/NPCs/Npc_Marry.png`. |
| Sofia | `Assets/Resources/Avatars/NPCs/Npc_Sofia_HR.png`. |

`InternEngineer_*` resources are player characters and must not replace NPCs such as Sofia. Nick's atlas also contains player slices; preserve the other slices, `.meta` GUID, and scene references when maintaining it. See [Player Avatar Selection](../11-ui-and-interaction/avatar-selection.md) for name restrictions and avatar configuration.

`Execute()` / `Tools/Ending/Add Optional HR Module Certificates` in `Assets/Editor/SetupHRModuleCertificates.cs` provides incremental setup that preserves installed UI and module content. `SetupHRDepartmentEnding` is a broader scene-creation tool. `SetupNpcSprites` still depends on the missing older `Npc_Nick.png` and writes Prefabs and scenes. When maintaining the current layout, inspect actual bindings first and do not run these older tools to reset content.

## Validation Methods and Coverage Boundaries

| Validation entry point | Main scope |
|---|---|
| `Assets/Editor/Tests/ModuleCertificateClaimsValidation.cs`, `Execute()` | Isolated-file validation: older saves, eligibility, idempotence, multiple slots, backups, corruption, and stale requests. |
| `Assets/Editor/Tests/HRModuleCertificatePlayValidation.cs`, `Begin/Status/Stop` | Real HR scene and Yarn: reception without eligibility, explicit viewing, collection of all four modules, final certificate, reviewing, and switching. |
| `Assets/Editor/Tests/HRSingleModuleCertificatePlayValidation.cs`, `Begin/Status/Stop` | Four separate test slots, each with only onboarding and one module signed off; checks locking of other certificates, actual issuance, and save restoration. |
| The same tool's `BeginWithPdfPause()` / `ContinueAfterPdf()` | Pauses at `pdf-inspection` after restoring the Big Data certificate display for manual inspection, then resumes cleanup. |
| `Assets/Editor/Tests/HRProductionResultValidation.cs`, `BeginOnlineFromCompleted()` | Checks save sources/hashes for completed concept levels and connects a copy to online HR validation; does not demonstrate full completion of Levels 6–10. |
| `Tools/Validation/PreviewHRCertificates.cs` | Checks the service-list and certificate layout in a temporary Preview Scene without saving the production scene. |

Play Mode tools start from MainMenu in Edit Mode, use separate Temp saves, and protect real Saves, preferences, and editor state. Invoke the compiled classes through Coplay rather than dynamically compiling the entire validation class with `InitializeOnLoad` again. Inspect result, error, runtimeError, and realSavesUnchanged in the current report; old test counts are not acceptance evidence for the current version.

Also check repeated dialogue-completion events and slot switching within the same scene, ensuring that old actions are consumed only once, old UI hides promptly, and no cross-slot collection occurs. Native Save PDF location selection, cancellation, overwrite confirmation, and target-device permissions require manual acceptance testing. A successful screenshot or PDF writer does not establish that the full system-dialog flow passed. Tests that automatically advance dialogue also do not prove that every spoken line played in full.
