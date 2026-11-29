# Perfect Heist 3D

**שלב חנות התכשיטים של Perfect Heist, בנוי מחדש בתלת-ממד.** זה חלק ב של מטלה 6 בקורס פיתוח משחקי מחשב (אוניברסיטת אריאל).

* **לשחק בדפדפן:** https://kfir-and-evyatar.itch.io/perfect-heist-3d
* **המשחק הדו-ממדי המקורי:** [Perfect-Heist-Code](https://github.com/Kfir-And-Evyatar-Game-Dev/Perfect-Heist-Code)
* **מסמכי התכנון:** [Perfect-Heist-Design](https://github.com/Kfir-And-Evyatar-Game-Dev/Perfect-Heist-Design)

## הרעיון

במשחק המקורי מתכננים שוד במבט מלמעלה על מפת משבצות. כאן נכנסים לנעליו של הפורץ ומבצעים את השוד בעצמכם, בגוף שלישי.

החנות היא בניין בן שתי קומות שבנוי לתוך צלע גבעה, ולכן הגובה של ה-Terrain הוא חלק מהמשחק:
* **הדלת הראשית** בקומת הקרקע פונה לרחוב. מאחורי הוויטרינות שלה יש שומר.
* **שביל עפר** בצד מזרח עולה מהרחוב לחצר שמאחורי החנות, בגובה הקומה השנייה. משם נכנסים דרך **הדלת האחורית** ישר לקומה העליונה, ליד הכספת.
* **מדרגות** בתוך החנות מחברות בין הקומות.

המטרה: לקחת את היהלום מהכספת בקומה העליונה (ולפי הרצון עוד תכשיטים מהוויטרינות), ולחזור לרכב המילוט בלי להיתפס.

הדרכים השונות פנימה הן כמו הגבולות במשחק המקורי: הכניסה הקדמית מהירה אבל מוארת ושמורה, השביל האחורי ארוך אבל יש בו מסתור. החוויה נשארת "תכנון והתגנבות", כמו שהוגדרה במסמכי התכנון.

## מקשים

| מקש | פעולה |
|---|---|
| W A S D | תנועה (ביחס לכיוון המצלמה) |
| עכבר | סיבוב המצלמה |
| Shift | ריצה (מהירה ורועשת) |
| C / Ctrl | התגנבות (איטית, שקטה ונמוכה, ושומרים רואים פחות רחוק) |
| E | לקחת שלל |
| Esc | לשחרר את העכבר (לחיצה מחזירה אותו) |

## איך זה בנוי

כל הסצנה נבנית בקוד מתוך התפריט **Tools ← Perfect Heist 3D ← Build Level Scene** ([LevelSceneBuilder.cs](Assets/Scripts/Editor/LevelSceneBuilder.cs#L39)). כל ערך אפשר לשנות ב-Inspector של הרכיבים, ולבנות מחדש רק את החלק שהשתנה (⋮ ← Rebuild).

### עולם תלת-ממדי עם Terrain
* **צורת הגבעה** מחושבת בקוד טהור ב-[TerrainShape.cs](Assets/Scripts/Core/TerrainShape.cs#L68):
  * רחוב ישר בגובה קומת הקרקע;
  * [מצוק](Assets/Scripts/Core/TerrainShape.cs#L89) מאחורי החנות, שעולה קומה אחת לחצר;
  * [שביל](Assets/Scripts/Core/TerrainShape.cs#L96) בשיפוע מתון;
  * [גבעות](Assets/Scripts/Core/TerrainShape.cs#L103) מסביב, עם רעש Perlin.
* [TerrainBuilder.cs](Assets/Scripts/World/TerrainBuilder.cs#L51) כותב את הגבהים ל-Terrain של יוניטי ו[צובע](Assets/Scripts/World/TerrainBuilder.cs#L102) חמש שכבות: כביש, מדרכה, דשא, שביל עפר, וסלע איפה שהשיפוע תלול.
  * את המרקמים הוא [מייצר בעצמו](Assets/Scripts/World/TerrainBuilder.cs#L138), כך שהם חוזרים בלי תפרים.
* **החנות** נבנית ב-[StoreBuilder.cs](Assets/Scripts/World/StoreBuilder.cs):
  * [רצפות](Assets/Scripts/World/StoreBuilder.cs#L149) עם חור מעל המדרגות;
  * [קירות](Assets/Scripts/World/StoreBuilder.cs#L178) עם דלתות וחלונות, שנחתכים לפי [WallMath.cs](Assets/Scripts/Core/WallMath.cs#L45);
  * [מדרגות](Assets/Scripts/World/StoreBuilder.cs#L213);
  * [ויטרינות](Assets/Scripts/World/StoreBuilder.cs#L255).
* **הרחוב**, כלומר רכב המילוט, הפנסים, הקירות הבלתי-נראים בקצה המפה ונקודות הסיור בחוץ, נבנה ב-[StreetBuilder.cs](Assets/Scripts/World/StreetBuilder.cs).

### תנועה בתלת-ממד
* [PlayerMover.cs](Assets/Scripts/Player/PlayerMover.cs#L51) מבוסס על CharacterKeyboardMover מהשיעור. הוא מזיז את הפורץ עם CharacterController וכוח משיכה, ו[מתרגם את מקשי ה-2D לכיוון על הקרקע](Assets/Scripts/Player/PlayerMover.cs#L86) ביחס למצלמה.
  * בהתגנבות [הגוף נמוך יותר](Assets/Scripts/Player/PlayerMover.cs#L95).
* [ThirdPersonCamera.cs](Assets/Scripts/Player/ThirdPersonCamera.cs#L38) מסתובבת עם העכבר. אם יש קיר בינה לבין הפורץ, [Sphere cast](Assets/Scripts/Player/ThirdPersonCamera.cs#L54) מקרב אותה, כדי שלא תראה דרך קירות בתוך החנות.
* [PlayerNoise.cs](Assets/Scripts/Player/PlayerNoise.cs#L22) קובע את מרחק השמיעה: 10 מטר בריצה, 4 בהליכה ו-1.2 בהתגנבות.

### מציאת מסלול (NavMesh)
* לשומרים יש NavMeshAgent. ה-NavMesh נאפה [בזמן ריצה](Assets/Scripts/World/LevelRandomizer.cs#L100) עם NavMeshSurface, מכיוון שהצמחייה האקראית משנה בכל משחק איפה אפשר ללכת.
* ה-NavMesh כולל את ה-Terrain, את שתי הקומות, את המדרגות ואת השביל. כך שומר שרודף אחריכם מוצא את הדרך במדרגות או סביב הגבעה בעצמו.

### מכונת מצבים
[GuardBrain.cs](Assets/Scripts/Core/GuardBrain.cs#L84) היא מכונת מצבים טהורה, בלי אובייקטים של יוניטי. יש בה ארבעה מצבים ומד "ערנות" בין 0 ל-1:

```
Patrol ──(רואה קצת / שומע)──► Suspicious ──(הגיע + הסתכל מסביב)──► Patrol
   └─────(ערנות = 1)─────────────┴──► Chase ──(לא רואה 2.5 שניות)──► Search ──► Patrol
```

* [הערנות](Assets/Scripts/Core/GuardBrain.cs#L112) עולה מהר יותר כשהפורץ קרוב, ויורדת כשלא רואים אותו.
* [GuardSenses.cs](Assets/Scripts/Guards/GuardSenses.cs#L35) הן העיניים והאוזניים:
  * הפורץ צריך להיות בתוך חרוט הראייה ([VisionMath.cs](Assets/Scripts/Core/VisionMath.cs#L12));
  * [Raycast](Assets/Scripts/Guards/GuardSenses.cs#L43) בודק שאין קיר או שיח באמצע;
  * השמיעה עוברת גם דרך קירות.
* [GuardController.cs](Assets/Scripts/Guards/GuardController.cs#L85) מחבר את החושים, המוח וה-NavMeshAgent.
  * [בכל מעבר מצב](Assets/Scripts/Guards/GuardController.cs#L103) הוא משנה מהירות ויעד: סיור לאורך המסלול, הליכה למקום החשוד, ו[ריצה אחרי הפורץ ותפיסה](Assets/Scripts/Guards/GuardController.cs#L138).
* [GuardAlertIcon.cs](Assets/Scripts/Guards/GuardAlertIcon.cs) מציג "?" צהוב או "!" אדום מעל השומר, ומאדים את הפנס שלו כשהוא רודף.

### יצירת שלב אקראי
[LevelRandomizer.cs](Assets/Scripts/World/LevelRandomizer.cs#L80) בונה את החלקים המשתנים מתוך **seed** אחד. הוא מופיע על המסך, ואפשר לקבוע אותו ב-Inspector (0 = חדש בכל פעם). אותו seed תמיד בונה אותו שלב:
* [עצים, שיחים וסלעים](Assets/Scripts/World/LevelRandomizer.cs#L181) מפוזרים ב"זריקת חצים" ([SeededPlacement.Scatter](Assets/Scripts/Core/SeededPlacement.cs#L16)): נקודה אקראית נפסלת אם היא קרובה מדי לנקודה אחרת, או [שוברת חוק](Assets/Scripts/World/LevelRandomizer.cs#L211) (רחוב, שביל, חנות, שיפוע תלול, נקודת סיור). הם משמשים מסתור, כי השיחים חוסמים את קו הראייה.
* [באילו ויטרינות יש תכשיטים](Assets/Scripts/World/LevelRandomizer.cs#L114) נקבע בבחירה בלי חזרות ([PickDistinct](Assets/Scripts/Core/SeededPlacement.cs#L50), בעזרת ערבוב Fisher-Yates).
* [איפה הכספת עם היהלום](Assets/Scripts/World/LevelRandomizer.cs#L126): אחד משלושה מקומות בקומה העליונה.
* [מסלול הסיור של כל שומר](Assets/Scripts/World/LevelRandomizer.cs#L161): 3 עד 5 נקודות מהאזור שלו, בסדר אקראי.

### מהלך המשחק
* [HeistGame.cs](Assets/Scripts/Game/HeistGame.cs#L73) מנהל את השלבים: תדריך, משחק, בריחה או תפיסה. בסוף אפשר [לשחק שוב](Assets/Scripts/Game/HeistGame.cs#L93) באותו שלב או בשלב חדש.
* [HeistHud.cs](Assets/Scripts/Game/HeistHud.cs) בונה את הטקסטים והמסכים.
* [LootCollector.cs](Assets/Scripts/Player/LootCollector.cs) ו-[Loot.cs](Assets/Scripts/Game/Loot.cs) אחראים על לקיחת השלל.

## בדיקות יחידה

הלוגיקה הלא-טריוויאלית נמצאת ב-[Assets/Scripts/Core](Assets/Scripts/Core), ב-assembly נפרד (PerfectHeist3D.Core) בלי תלות בסצנה. הבדיקות ב-[Assets/Tests/EditMode](Assets/Tests/EditMode). מריצים אותן מ-Window ← General ← Test Runner ← EditMode.

| קובץ | מה נבדק |
|---|---|
| [GuardBrainTests](Assets/Tests/EditMode/GuardBrainTests.cs) | כל מעברי מכונת המצבים: נשאר בסיור, רעש ← חשד, מבט קצר ← חשד ומבט ארוך ← מרדף, קרוב מעלה ערנות מהר יותר, חזרה לסיור אחרי הסתכלות, איבוד קשר עין ← חיפוש, וחיפוש שמוצא שוב ← מרדף |
| [VisionMathTests](Assets/Tests/EditMode/VisionMathTests.cs) | חרוט הראייה (טווח, זווית, מאחור), חוזק הראייה לפי מרחק, שמיעה לפי רדיוס |
| [SeededPlacementTests](Assets/Tests/EditMode/SeededPlacementTests.cs) | אותו seed נותן אותו שלב ו-seed אחר נותן שלב אחר, מרחק מינימלי בין נקודות, חוקי איסור, עצירה כשאין מקום, בחירה בלי חזרות, ערבוב |
| [TerrainAndWallTests](Assets/Tests/EditMode/TerrainAndWallTests.cs) | הרחוב בגובה הקרקע, החצר בגובה קומה, השביל עולה כל הזמן ונשאר עביר, המצוק תלול מדי ללכת בו, הגבעות מסביב, וחיתוך דלתות וחלונות בקיר (כולל חפיפות וקצוות) |

כל 33 הבדיקות עוברות.

## קרדיטים

* **תכנות ועיצוב:** כפיר נזרי ואביתר אהרון.
* כל הגרפיקה בנויה מצורות בסיס של יוניטי ומרקמים שנוצרים בקוד, בלי נכסים חיצוניים.
* על בסיס פרויקט הדוגמה של הקורס [06-3d-terrain-ai](https://github.com/gamedev-at-ariel/06-3d-terrain-ai) (CharacterKeyboardMover, StateMachine, NavMesh).
