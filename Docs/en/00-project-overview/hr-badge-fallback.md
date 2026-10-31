# HR Certificate Eligibility and Persistence Fallback

[中文](../../zh/00_%E9%A1%B9%E7%9B%AE%E6%80%BB%E8%A7%88/HRBadgeFallback%E8%AF%B4%E6%98%8E.md) · **English**

## Eligibility Checks

HR reception and returning to the hall have no eligibility gate. The certificate list requires the current slot to have eligibility for at least one certificate and the player to explicitly choose to view it. Selecting a certificate checks its corresponding eligibility again.

`Assets/Scripts/UI/Ending/HREndingCertificateController.cs` reuses `HasBadgeOrLocalResult` from `Assets/Scripts/Training/Shared/Prerequisites/LearningPrerequisiteGuard.cs`, accepting any of these sources:

1. `GameManager` currently holds the corresponding badge.
2. Detailed results in the current active slot contain historical sign-off.
3. The current slot's `game_save.json.signedOffBadges` records the corresponding sign-off, covering older saves missing detailed results.

| Certificate | Badge | Detailed result source |
|---|---:|---|
| Mechatronics | 2 | `mechatronics` in `concept_room_results.json`. |
| IoT | 3 | `iot` in the same file. |
| CPS | 4 | `cps` in the same file. |
| Big Data & Analytics | 5 | `big_data` in the same file. |
| Final internship certificate | 10 | Concept Test in `product_design_results.json`. |

The corresponding persistence module determines eligibility from detailed results. `signedOffEver = true` retains eligibility; older formats are supported when `marryReviewed = true` and a passing state exists. The normal pass threshold for Levels 2–10 is `score >= 5`. A first passing result without review does not allow collection. A low-scoring replay after historical sign-off does not revoke eligibility.

The controller also requires a valid active slot. Each of the four modules is checked independently of whether the final certificate has been collected. Module eligibility, module collection state, and final internship completion are distinct concepts.

## Separate Eligibility from Collection

`module_certificate_claims.json` records only the first collection time for each module. A missing file does not affect sign-off eligibility, and older saves may collect certificates later. Collected certificates can be viewed or exported again; saving a PDF is not a collection prerequisite. Records use schema 1, slot-identity revalidation, atomic replacement, and `.bak`. Corrupt or unknown-version records are not overwritten with empty records, and reads do not automatically use the backup.

Reception actions are consumed once after dialogue ends. Switching slots clears the previous selection and waits for the new slot to restore before restarting reception. See [HR and NPC Architecture](hr-and-npc-architecture.md) for the full flow, Inspector configuration, and validation tools, and [Save and Load](../12-configuration-and-data/save-and-load.md) for write constraints.

## Validation Boundaries

Use isolated test slots to check an unsigned passing result, a low-scoring revision after historical sign-off, main-save sign-off with missing detailed entries, one signed module, all sign-offs, and a missing claims file. Verify that only the corresponding certificates unlock, later collection does not change the story, and collection state is not shared across slots.

Final-certificate tests require Badge 10 eligibility. If only Level 1 and one concept module are complete, it is normal for the other modules and final certificate to remain locked. Automated checks do not replace acceptance testing of the native Save PDF dialog and export on the target device.
