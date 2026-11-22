# طبقة الأنظمة الأساسية — حُرّاس النيل

## الموجود في هذه الدفعة

- `Assets/Scripts/Core/ResourceWallet.cs`: رصيد الغلال وخشب النخيل والنحاس واللازورد، سعة المخازن، إنتاج الموارد، صرف ذري للتكاليف، وإنتاج أثناء الغياب حتى 7 أيام.
- `Assets/Scripts/Core/SaveSystem.cs`: حفظ JSON بإصدار، ملف أساسي ونسخة احتياطية في `Application.persistentDataPath` مع نسخة PlayerPrefs، وقاعدة لترحيل الإصدارات.
- `Assets/Scripts/Core/GameRuntime.cs`: تهيئة المدينة، طابور بناء واحد، بحث، تدريب، تقدم الطوابير أثناء إغلاق اللعبة، تقدم الأبطال، المهام، حساب القوة والحفظ التلقائي كل 20 ثانية.
- `Assets/Scripts/Core/ArabicShaper.cs` و`L.cs`: جدول عربي/إنجليزي، تشكيل الحروف وعكس ترتيب العرض للنص العربي، إبقاء الكلمات اللاتينية والأرقام باتجاهها، ومفتاح تبديل اللغة. استخدم `L.Get("key")` للنص المرئي، أو `L.Raw("key")` عند الحاجة إلى النص غير المشكّل.
- `Assets/Scripts/Data/GameDefinitions.cs`: تعريفات المباني حتى المستوى 35، وحدات ذات 12 رتبة، 13 بطلًا بثلاث مهارات عند المستويات 1 و20 و30، شجرة بحث من أربعة فروع، وسلسلة مهام. الأسماء فرعونية بالعربية والإنجليزية.
- `Assets/Editor/GameDatabaseCreator.cs`: من قائمة Unity: **Guardians of Nile > Create Default Game Database** لإنشاء `Assets/GameDatabase.asset`.

`GameRuntimeBootstrap` ينشئ مدير الأنظمة تلقائيًا عند بدء اللعبة؛ لا يحتاج تعديل مشهد `Main` أو ملف `AncientNileDefense.cs`.

## الاستعمال من واجهة أو سكربت

```csharp
GameRuntime game = GameRuntime.Instance;
long grain = game.Wallet.Get(ResourceType.Grain);
bool queued = game.TryStartUpgrade(BuildingType.OfferingHall);
int level = game.BuildingLevel(BuildingType.OfferingHall);
L.SetLanguage(Language.English); // أو Language.Arabic
string title = L.Get("bld.hall");
```

استمع إلى `StateChanged` لتحديث واجهة الموارد والطوابير، وإلى `Notice` لعرض رسائل الأخطاء/النجاح المعرّبة. الترقية تتطلب الرصيد، مستوى المعبد الأعظم، المباني السابقة، وخلو طابور البناء.

## دقة بيانات Last Z

المصدر المرجعي يوفّر جداول HQ/المباني والأبطال. أُدخلت قيم HQ التي كانت متاحة لدينا حرفيًا للمستويات **1–5 و10 و20 و30 و35**؛ بقية المستويات، تكاليف بقية المباني، أزمنة البحث/التدريب، وتأثيرات الأبطال حاليًا منحنيات توازن أولية وليست ادعاءً بأنها تطابق الخادم الحي. شروط HQ تتبع ترتيب المتطلبات المنشور، بينما مستويات بعض المباني المطلوبة تقريبية. يلزم استكمال الاستيراد والتحقق من جدول المستويات الكامل قبل اعتبار الأرقام مطابقة 1:1.

## ملاحظة الخط العربي

`ArabicShaper` يقدّم تشكيلًا واتجاهًا أساسيين مناسبين لواجهة النموذج الحالي. استخدم خط Unity يحتوي حروف Arabic Presentation Forms؛ بعض الخطوط لا تتضمنها. عند إضافة TextMeshPro/مكوّن RTL لاحقًا، عطّل `ArabicShaper.Enabled` لتجنب تشكيل النص مرتين. هذه الطبقة لا تغيّر واجهة النموذج الحالية ولا تستبدل اختبارها داخل Unity.

## التحقق

المشروع مضبوط على Unity `2022.3.20f1`. لا يتوفر Unity Editor أو C# toolchain في بيئة العمل الحالية، لذلك لم أتمكن من تشغيل تجميع Unity أو اختبار Play Mode هنا. افتح المشروع في ذلك الإصدار للتحقق من الاستيراد وتجربة الحفظ والطوابير.
