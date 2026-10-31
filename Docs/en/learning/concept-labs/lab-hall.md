# Concept lab hall

[中文](../../../zh/learning/concept-labs/lab-hall.md) · **English**

Enter the concept hall from the main office. Its central aisle leads to four labs. After your first complete run in a lab, return to Marry just right of center for the report review. The exit at the bottom leads back to the main office.

## Scene Role

`Assets/Scenes/GameScene2.unity` represents NovaTech's Concept Learning Center during Week 1. It shares GameSceneProject's warm corporate-internship art style without using product-design project content.

The near-vertical overhead layout places CPS upper-left, IoT upper-right, Mechatronics lower-left, and Big Data lower-right. Continuous L-shaped inner walls separate each training area from the central review atrium, leaving one doorway facing the hall. The two lower areas have no outer walls at the screen edges, suggesting rooms continue off-screen; their inner hall-facing walls remain continuous except at entrances. The center retains a clear cross-shaped route. Marry's review point is slightly right of center, players enter from bottom center, and the Main Office exit is embedded in the bottom wall.

## Visual Composition

The background is a 1920×1080 training center in warm corporate colors. Focal points are a CPS console, IoT sensor bench, Mechatronics robot-arm workbench, and Big Data analytics desk/server. The central four-frame Concept Network Display cycles through illuminated concept nodes. Existing `ObjectBlinker` drives ground guidance with warm glow and gentle scale breathing. Navigation collisions cover visible walls, workbenches, servers, the central display table, and exit planters.

## Art assets and scene preview

- Background: `Assets/Art/ConceptLearningHall/Backgrounds/GameScene2_ConceptLearningCenter_Partitioned_Background.png`
- Guidance marker: `Assets/Art/ConceptLearningHall/VFX/ConceptLearningGuidance.png`
- Sign panel: `Assets/Art/ConceptLearningHall/VFX/ConceptLearningPanel.png`
- Central animation frames: `Assets/Art/ConceptLearningHall/VFX/ConceptNetworkDisplay_01.png` through `ConceptNetworkDisplay_04.png`
- Animation assets: `Assets/Art/ConceptLearningHall/Animations/ConceptNetworkDisplayLoop.anim` and `ConceptNetworkDisplay.controller`

Open `Assets/Scenes/GameScene2.unity` and inspect the background, signs and central display under `NovaTechConceptLearningCenterArt` in the Scene view. Check the main camera framing at 1920 × 1080 in the Game view. Each of the six functional roots has an `ObjectBlinker`. Expand its `ConceptLearningGuidanceVisual` child and inspect the visual target. In Play Mode, follow the current task to the indicated lab entrance, Marry or the exit and check that the pulse appears at the actual trigger.

## Editable Scene Hierarchy

Environment art is grouped under `NovaTechConceptLearningCenterArt`; Marry's sign follows the functional root:

- `Background/ConceptLearningCenterFloor`: a single background SpriteRenderer.
- `CorporateSignage/.../SignPanel/SignText`: hall, room, and exit signs. Moving `SignPanel` also moves `SignText`; keep font size at least 40.
- `AnimatedDisplays/ConceptNetworkDisplay`: the central four-frame animation and Animator.
- `GuidanceSystem`: static colored strips below the four room signs.
- `NavigationColliders`: walls, furniture, and screen-boundary collisions aligned to the background.

The six actual progression-guidance graphics live outside the art root, as `ConceptLearningGuidanceVisual` children of existing functional objects. Their original `ObjectBlinker` components therefore continue receiving Yarn and cross-scene requests.

Marry's sign is at `ResultTrigger/MarryReviewSign/SignPanel/SignText`. The sign and guidance graphics move and appear with `ResultTrigger`. The persistent `MarryProgressionVisibility` component lives outside that root.

The six targets use `blinkSpeed = 1.95`, maximum glow alpha `0.82`, maximum 2D light intensity `1.85`, outer radius `1.42`, and peak scale expansion `16%`. A small glow remains at the trough rather than disappearing; marker and outer ring expand together at the peak to make the next entrance readable against warm surroundings. `pulseScaleAmount` and `minGlowAlpha` are `ObjectBlinker` Inspector parameters, defaulting to zero in other scenes.

## Required Functional Contracts

- Scene configuration owns player object `Engineer`, `Player` Tag, character SpriteRenderer/Animator, PlayerController2D, Rigidbody2D, Collider2D, and PlayerAvatarApplier.
- Marry retains `ResultTrigger`, its SpriteRenderer, Collider2D, ObjectBlinker, and `ConceptRoomResultTrigger`. `startNode` remains `ConceptRoom_Result`; `triggerOnce` remains false.
- Preserve these exact entrance names and destinations:
  - `EnterMechantronicsRoomTrigger` -> `RoomMechantronics`
  - `EnterCPSRoomTrigger` -> `RoomCPS`
  - `EnterIoTRoomTrigger` -> `RoomIoT`
  - `EnterBigDataRoomTrigger` -> `RoomBigData`
- `ExitTrigger` continues returning to `GameScene`.
- Preserve the functionality of the entire `Dialogue System` tree, root `EventSystem`, `Main Camera`, and `Global Light 2D`.
- Keep exactly six ObjectBlinkers: four entrances, `ResultTrigger`, and `ExitTrigger`. Yarn and `BlinkRequestRegistry` reference these names directly; do not rename them.
- Existing Badge Gate fields on the four entrances have not been enabled or overwritten.

## Use and Verification

Check that all six guidance visuals are visible without obscuring doorways, the player, or Marry; confirm four destination scenes and result triggering, then wall/furniture blocking and doorway passage. Runtime `PlayerAvatarApplier` applies the active-save avatar; the edit-mode default may differ.

Walls and furniture are baked into one raster background. Moving architectural elements requires editing/regenerating the background and updating `NavigationColliders` together; do not move only collisions. Signs, central animation, six guidance graphics, player, Marry, entrances, and exit are separate Inspector-editable objects.

Adjust sign positions on the existing scene objects. Marry's stage visibility and sign-off are described in the [results feedback module](results-and-transcripts.md).
