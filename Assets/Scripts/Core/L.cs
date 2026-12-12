using System.Collections.Generic;

namespace Nile
{
    public enum Language
    {
        Arabic = 0,
        English = 1
    }

    /// <summary>
    /// Bilingual text table. Every key is stored as an (Arabic, English) pair; the active
    /// language decides which one is served. Arabic strings are automatically shaped for
    /// right-to-left display by <see cref="ArabicShaper"/>.
    /// </summary>
    public static class L
    {
        public static Language Current = Language.Arabic;

        public static System.Action LanguageChanged;

        private static readonly Dictionary<string, string> Arabic = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> English = new Dictionary<string, string>();
        private static bool initialised;

        public static void SetLanguage(Language language)
        {
            Current = language;
            if (LanguageChanged != null) LanguageChanged();
        }

        public static void Toggle() => SetLanguage(Current == Language.Arabic ? Language.English : Language.Arabic);

        /// <summary>Raw (unshaped) string in the active language.</summary>
        public static string Raw(string key)
        {
            Init();
            string value;
            if (Current == Language.Arabic && Arabic.TryGetValue(key, out value)) return value;
            if (English.TryGetValue(key, out value)) return value;
            return key;
        }

        /// <summary>Display string: shaped and reordered when the active language is Arabic.</summary>
        public static string Get(string key)
        {
            string raw = Raw(key);
            return Current == Language.Arabic ? ArabicShaper.Shape(raw) : raw;
        }

        public static string Get(string key, params object[] args)
        {
            string formatted = string.Format(Raw(key), args);
            return Current == Language.Arabic ? ArabicShaper.Shape(formatted) : formatted;
        }

        /// <summary>Formats a number using Latin digits (kept LTR inside Arabic text).</summary>
        public static string N(double value)
        {
            if (value >= 1e12) return (value / 1e12).ToString("0.##") + "T";
            if (value >= 1e9) return (value / 1e9).ToString("0.##") + "B";
            if (value >= 1e6) return (value / 1e6).ToString("0.##") + "M";
            if (value >= 1e4) return (value / 1e3).ToString("0.#") + "K";
            return ((long)value).ToString("#,0");
        }

        public static string Duration(double seconds)
        {
            if (seconds < 1) return "0s";
            if (seconds < 60) return ((int)seconds) + "s";
            if (seconds < 3600) return ((int)(seconds / 60)) + "m " + ((int)(seconds % 60)) + "s";
            if (seconds < 86400) return ((int)(seconds / 3600)) + "h " + ((int)((seconds % 3600) / 60)) + "m";
            int days = (int)(seconds / 86400);
            if (days > 999) return "999d+";
            return days + "d " + ((int)((seconds % 86400) / 3600)) + "h";
        }

        private static void Add(string key, string ar, string en)
        {
            Arabic[key] = ar;
            English[key] = en;
        }

        private static void Init()
        {
            if (initialised) return;
            initialised = true;

            // ---- Shell / HUD -------------------------------------------------
            Add("game.title", "حُرّاس النيل", "GUARDIANS OF THE NILE");
            Add("game.subtitle", "مدينة المعبد — قلب الصحراء", "Temple City of the Two Lands");
            Add("ui.language", "EN", "ع");
            Add("ui.close", "إغلاق", "CLOSE");
            Add("ui.city", "المدينة", "CITY");
            Add("ui.back", "رجوع", "BACK");
            Add("ui.upgrade", "ترقية", "UPGRADE");
            Add("ui.build", "بناء", "BUILD");
            Add("ui.max", "أقصى مستوى", "MAX LEVEL");
            Add("ui.locked", "مُقفل", "LOCKED");
            Add("ui.required", "مطلوب", "REQUIRED");
            Add("ui.level", "مستوى", "LV");
            Add("ui.cost", "التكلفة", "COST");
            Add("ui.time", "المدة", "TIME");
            Add("ui.power", "القوة", "POWER");
            Add("ui.free", "مجانًا", "FREE");
            Add("ui.instant", "فورًا", "INSTANT");
            Add("ui.speedUp", "تسريع", "SPEED UP");
            Add("ui.collect", "استلام", "COLLECT");
            Add("ui.train", "تدريب", "TRAIN");
            Add("ui.research", "بحث", "RESEARCH");
            Add("ui.queue", "طابور البناء", "BUILD QUEUE");
            Add("ui.idle", "لا يوجد عمل جارٍ", "IDLE");
            Add("ui.done", "تم", "DONE");
            Add("ui.open", "فتح", "OPEN");
            Add("ui.select", "اختيار", "SELECT");
            Add("ui.pending", "بانتظار المكتبة", "AWAITING LIBRARY");
            Add("TAB.city", "المدينة", "CITY");
            Add("TAB.army", "الجيش", "ARMY");
            Add("TAB.research", "الأبحاث", "RESEARCH");
            Add("TAB.heroes", "الأبطال", "HEROES");
            Add("TAB.quests", "المهام", "QUESTS");

            // ---- Resources ---------------------------------------------------
            Add("res.food", "غلال", "Grain");
            Add("res.wood", "نخيل", "Palm Wood");
            Add("res.steel", "نحاس", "Bronze");
            Add("res.zent", "لازورد", "Lapis");
            Add("res.food.short", "غلال", "Grain");
            Add("res.wood.short", "نخيل", "Palm");
            Add("res.steel.short", "نحاس", "Bronze");
            Add("res.zent.short", "لازورد", "Lapis");
            Add("res.capacity", "السعة", "Capacity");
            Add("res.produce", "الإنتاج/ساعة", "Per hour");
            Add("res.notEnough", "موارد غير كافية", "Not enough resources");

            // ---- Quick stats bar --------------------------------------------
            Add("hud.hall", "المعبد الأعظم", "Great Temple");
            Add("hud.heroCap", "حد الأبطال", "Hero cap");
            Add("hud.power", "قوة المدينة", "City power");
            Add("hud.heroes", "الأبطال", "Heroes");
            Add("hud.troops", "الجيش", "Army");
            Add("hud.quests", "المهام", "Quests");
            Add("hud.heroesOnWall", "أبطال على السور", "Heroes on the wall");

            // ---- Buildings ---------------------------------------------------
            Add("bld.hall", "المعبد الأعظم", "Great Temple");
            Add("bld.hall.desc", "قلب المدينة. كل ترقية ترفع سقف مستوى المباني والأبطال وتفتح مبانٍ جديدة.", "Heart of the city. Each upgrade raises building and hero level caps and unlocks new structures.");
            Add("bld.library", "بيت تحوت", "House of Thoth");
            Add("bld.library.desc", "دار الحكمة والبحث، حيث تُنقش تقنيات الجيش والإنتاج والسرعة.", "The research centre where technologies for army, production and speed are inscribed.");
            Add("bld.wall", "أسوار حورس", "Rampart of Horus");
            Add("bld.wall.desc", "الدفاع الأول للمدينة، حصن منيع تحت حماية حورس.", "The city’s first defence, a mighty rampart under the protection of Horus.");
            Add("bld.granary", "صوامع الغلال", "Grain Silos");
            Add("bld.granary.desc", "تخزين الغلال ورفع سعتها، مع إنتاج مستمر.", "Stores grain, raises its capacity and generates it over time.");
            Add("bld.woodcamp", "بساتين النخيل", "Palm Groves");
            Add("bld.woodcamp.desc", "مصدر خشب النخيل المستخدم في البناء والأبحاث.", "Source of palm wood used by construction and research.");
            Add("bld.mine", "مناجم النحاس", "Bronze Mines");
            Add("bld.mine.desc", "صهر النحاس للعتاد والترقيات المتقدمة.", "Smelts bronze for gear and advanced upgrades.");
            Add("bld.lapiscamp", "محاجر اللازورد", "Lapis Quarries");
            Add("bld.lapiscamp.desc", "أحجار اللازورد النادرة لأبحاث المستويات العليا.", "Rare lapis for high-tier research and buildings.");
            Add("bld.barracks", "معسكر العربات", "Chariotry Camp");
            Add("bld.barracks.desc", "معسكر عتاد قوات العربات والهجوم البري.", "A camp that prepares the city’s chariotry and assault forces.");
            Add("bld.archery", "معسكر الرماة", "Archers Camp");
            Add("bld.archery.desc", "تدرّب رماة النيل — وحدات بعيدة المدى.", "Trains Nile Archers, the ranged troops.");
            Add("bld.stables", "فرسان سِت", "Cavalry of Set");
            Add("bld.stables.desc", "تدرّب عربات الحرب — أسرع الوحدات وأعلاها في الهجوم.", "Trains War Chariots, the fastest and hardest-hitting troops.");
            Add("bld.training", "ثكنة أنوبيس", "Barracks of Anubis");
            Add("bld.training.desc", "ترفع مستوى الوحدات وتزيد قدرة الجيش.", "Raises troop level and army capacity.");
            Add("bld.healing", "دار الحياة", "House of Life");
            Add("bld.healing.desc", "يعالج الجرحى بعد المعارك بدل فقدانهم.", "Heals wounded troops after battles instead of losing them.");
            Add("bld.scout", "مسلات المراقبة", "Watch Obelisks");
            Add("bld.scout.desc", "يرصد تحركات الغزاة ويكشف مواقع الموارد.", "Spots raider movements and reveals resource nodes.");
            Add("bld.altar", "مجلس النُمّار", "Nomarch Court");
            Add("bld.altar.desc", "مجلس حكام الأقاليم لتنسيق التحالف والدفاع عن المدينة.", "A council of provincial leaders coordinating alliances and city defence.");
            Add("bld.warcouncil", "مجلس الحرب", "War Council");
            Add("bld.warcouncil.desc", "مركز قيادة الجيوش والتخطيط لحماية الأراضي.", "Military command centre for planning the defence of the Two Lands.");

            // ---- Building states / errors -----------------------------------
            Add("msg.enqueued", "بدأ العمل في الطابور", "Work queued");
            Add("msg.busy", "المبنى مشغول بالفعل", "That building is already busy");
            Add("msg.hallRequired", "رقِّ المعبد الأعظم أولًا", "Upgrade the Great Temple first");
            Add("msg.needBuilding", "تتطلب مبنى آخر بمستوى أعلى", "Requires another building at a higher level");
            Add("msg.needLibrary", "يجب بناء بيت تحوت أولًا", "Build the House of Thoth first");
            Add("msg.queueFull", "طابور البناء ممتلئ", "Build queue is full");
            Add("msg.maxLevel", "وصل إلى أقصى مستوى", "Already at max level");
            Add("msg.collected", "تم استلام الموارد", "Resources collected");
            Add("msg.nothingToCollect", "لا يوجد شيء للاستلام", "Nothing to collect yet");
            Add("msg.troopQueued", "تم إرسال الوحدة للتدريب", "Troop sent to training");
            Add("msg.populationFull", "سعة الجيش ممتلئة", "Army capacity reached");
            Add("msg.healed", "تم علاج الجرحى", "Wounded troops healed");

            // ---- Troops ------------------------------------------------------
            Add("troop.spear", "حراب المعبد", "Temple Spears");
            Add("troop.archer", "رماة النيل", "Nile Archers");
            Add("troop.chariot", "عربات الحرب", "War Chariots");
            Add("troop.role.infantry", "مشاة", "Infantry");
            Add("troop.role.ranged", "رماية", "Ranged");
            Add("troop.role.cavalry", "عربات", "Chariots");
            Add("troop.tier", "الرتبة", "Tier");
            Add("troop.count", "العدد", "Count");
            Add("troop.wounded", "جرحى", "Wounded");
            Add("troop.attack", "هجوم", "ATK");
            Add("troop.defense", "دفاع", "DEF");
            Add("troop.health", "صحة", "HP");
            Add("troop.speed", "سرعة", "SPD");
            Add("troop.capacity", "السعة", "Capacity");
            Add("troop.training", "قيد التدريب", "In training");

            // ---- Heroes ------------------------------------------------------
            Add("hero.roster", "أبطال المعبد", "Temple Heroes");
            Add("hero.roster.desc", "اجمع الأبطال، ارفع نجومهم، ووزّعهم على السور أو الجيش.", "Recruit heroes, raise their stars, assign them to wall or army.");
            Add("hero.skills", "المهارات", "Skills");
            Add("hero.stars", "النجوم", "Stars");
            Add("hero.shards", "شظايا", "Shards");
            Add("hero.level", "المستوى", "Level");
            Add("hero.wall", "على السور", "On Wall");
            Add("hero.march", "مع الجيش", "With Army");
            Add("hero.assigned", "مُعيّن", "ASSIGNED");
            Add("hero.unassigned", "غير مُعيّن", "UNASSIGNED");
            Add("hero.unlock", "استدعاء", "SUMMON");
            Add("hero.upgradeStars", "ترقية النجوم", "STAR UP");
            Add("hero.passive", "مهارة سلبية", "Passive");
            Add("hero.active", "مهارة قتالية", "Combat skill");
            Add("hero.rarity.S", "أسطوري", "Legendary");
            Add("hero.rarity.A", "نادر", "Epic");
            Add("hero.rarity.B", "عادي", "Rare");
            Add("hero.role.dps", "ضرر", "DPS");
            Add("hero.role.tank", "دفاع", "Defence");
            Add("hero.role.support", "دعم", "Support");
            Add("hero.role.gather", "إنتاج", "Production");
            Add("hero.role.research", "أبحاث", "Research");
            Add("hero.role.construction", "بناء", "Construction");
            Add("hero.power", "قوة البطل", "Hero power");
            Add("hero.capReached", "وصلت لحد الأبطال — ارفع المعبد الأعظم", "Hero cap reached — upgrade the Great Temple");

            // ---- Research ----------------------------------------------------
            Add("res.tree", "شجرة النقوش", "Inscription Tree");
            Add("research.economy", "الاقتصاد", "Economy");
            Add("research.military", "الجيش", "Military");
            Add("research.defense", "الدفاع", "Defence");
            Add("research.speed", "السرعة", "Speed");
            Add("research.requirement", "يتطلب", "Requires");
            Add("research.inProgress", "بحث جارٍ", "Researching");
            Add("research.done", "مكتمل", "Completed");
            Add("research.bonus", "المكافأة", "Bonus");
            Add("msg.researchStarted", "بدأ البحث", "Research started");
            Add("msg.researchBusy", "البحث مشغول", "Research already running");
            Add("msg.prereqMissing", "لم تحقق شروط البحث", "Research prerequisites not met");

            // ---- Quest chain -------------------------------------------------
            Add("quest.title", "طريق الحُرّاس", "Path of the Guardians");
            Add("quest.reward", "المكافأة", "Reward");
            Add("quest.complete", "تم", "DONE");
            Add("quest.claim", "استلام المكافأة", "CLAIM");
            Add("quest.locked", "مغلق", "LOCKED");
            Add("quest.hint", "أكمل المهمة للمتابعة", "Finish this objective to continue");

            // ---- Egyptian roster / technology names -------------------------
            Add("faction.horus", "عيون حورس", "Eyes of Horus");
            Add("faction.ra", "أبناء رع", "Children of Ra");
            Add("faction.anubis", "حماة أنوبيس", "Guardians of Anubis");
            Add("hero.meryt", "مِريت", "Meryt");
            Add("hero.khepri", "خِپري", "Khepri");
            Add("hero.neferu", "نِفرو", "Neferu");
            Add("hero.pashet", "پاشِت", "Pashet");
            Add("hero.montu", "منتو", "Montu");
            Add("hero.tia", "تيا", "Tia");
            Add("hero.baket", "باكِت", "Baket");
            Add("hero.sobek", "سوبِك", "Sobek");
            Add("hero.hori", "حوري", "Hori");
            Add("hero.nakht", "ناخت", "Nakht");
            Add("hero.mut", "موت", "Mut");
            Add("hero.amenem", "أمنم", "Amenem");
            Add("hero.seshat", "سشات", "Seshat");
            Add("hero.skill.attack.name", "قوة الهجوم", "Attack Strength");
            Add("hero.skill.defence.name", "درع الجيش", "Army Guard");
            Add("hero.skill.command.name", "أمر المسير", "March Command");
            Add("hero.skill.attack", "يزيد ضرر القوات", "Increases troop attack");
            Add("hero.skill.defence", "يعزّز دفاع الجيش", "Bolsters army defence");
            Add("hero.skill.command", "يرفع قوة المسير", "Increases march strength");
            Add("hero.assignment.army", "إسناد للجيش", "Assign Army");
            Add("hero.assignment.army.on", "مع الجيش ✓", "Army ✓");
            Add("hero.assignment.wall", "إسناد للسور", "Assign Wall");
            Add("hero.assignment.wall.on", "مع السور ✓", "Wall ✓");
            Add("tech.grain", "وفرة المحاصيل", "Abundant Harvest");
            Add("tech.grain.desc", "يرفع إنتاج الغلال.", "Increases grain production.");
            Add("tech.palm", "صناعة النخيل", "Palm Craft");
            Add("tech.palm.desc", "يرفع إنتاج خشب النخيل.", "Increases palm wood production.");
            Add("tech.bronze", "أفران النحاس", "Bronze Furnaces");
            Add("tech.bronze.desc", "يرفع إنتاج النحاس.", "Increases bronze production.");
            Add("tech.spear", "تدريب الحراب", "Spear Drill");
            Add("tech.spear.desc", "يزيد قوة حراب المعبد.", "Improves Temple Spears.");
            Add("tech.archer", "صناعة الأقواس", "Bowcraft");
            Add("tech.archer.desc", "يزيد قوة رماة النيل.", "Improves Nile Archers.");
            Add("tech.chariot", "عجلات الحرب", "War Chariot Wheels");
            Add("tech.chariot.desc", "يزيد قوة عربات الحرب.", "Improves War Chariots.");
            Add("tech.wall", "حجارة التحصين", "Fortification Masonry");
            Add("tech.wall.desc", "يقوّي سور المدينة.", "Strengthens the city wall.");
            Add("tech.healing", "فنون الشفاء", "Healing Arts");
            Add("tech.healing.desc", "يزيد سرعة علاج الجرحى.", "Speeds up healing.");
            Add("tech.speed", "رسل حورس", "Messengers of Horus");
            Add("tech.speed.desc", "يسرّع حركة القوات.", "Increases march speed.");
            Add("tech.build", "بنّاؤو المعبد", "Temple Builders");
            Add("tech.build.desc", "يسرّع أعمال البناء.", "Increases construction speed.");
            Add("quest.first", "ترميم المعبد الأعظم", "Restore the Great Temple");
            Add("quest.first.desc", "ارفع المعبد الأعظم إلى المستوى الثاني.", "Upgrade the Great Temple to level two.");
            Add("quest.wall", "حماية المدينة", "Protect the City");
            Add("quest.wall.desc", "أقم سور المدينة.", "Build the City Wall.");
            Add("quest.library", "بيت تحوت", "House of Thoth");
            Add("quest.library.desc", "ابنِ بيت تحوت لبدء الأبحاث.", "Build the House of Thoth to begin research.");
            Add("quest.train", "حرّاس المعبد", "Temple Guards");
            Add("quest.train.desc", "درّب حرّاسين من حراب المعبد.", "Train two Temple Spears.");
            Add("quest.research", "أولى النقوش", "First Inscription");
            Add("quest.research.desc", "ابدأ أول أبحاثك في بيت تحوت.", "Start your first research at the House of Thoth.");

            // ---- Misc --------------------------------------------------------
            Add("msg.saved", "تم الحفظ", "Saved");
            Add("ui.heal", "علاج الجرحى", "HEAL WOUNDED");
            Add("msg.resetWarning", "سيتم حذف تقدّمك بالكامل", "This deletes all progress");
            Add("msg.reset", "بدء مدينة جديدة", "NEW CITY");
            Add("msg.offline", "إنتاج أثناء غيابك", "While you were away");
            Add("hud.gold", "ذهب", "GOLD");
            Add("hud.stone", "حجر", "STONE");
            Add("hud.palace", "قصر القيادة", "COMMAND PALACE");
            Add("hud.guard", "الحرس", "GUARD");
            Add("hud.ready", "مستعد", "READY");
            Add("hud.startRaid", "ابدأ الغارة", "START RAID");
            Add("hud.upgradeArchers", "طوّر الرماة", "UPGRADE ARCHERS");
            Add("hud.upgradePalace", "طوّر القصر", "UPGRADE PALACE");
            Add("hud.gameOver", "سقط قصر القيادة", "THE COMMAND PALACE HAS FALLEN");
            Add("hud.gameOverHint", "طوّر دفاعاتك وحاول من جديد.", "Upgrade your defenses and try again.");
            Add("hud.waveCleared", "انتهت الغارة", "WAVE CLEARED");
            Add("hud.suppliesArrived", "وصلت الإمدادات", "SUPPLIES ARRIVED");
            Add("hud.wave", "الغزوة", "Raid");
            Add("hud.raidStart", "صدّ الغزاة", "DEFEND");
            Add("hud.raidActive", "الغزاة يهاجمون", "RAID IN PROGRESS");
            Add("hud.raidWon", "صدّ الغزاة بنجاح", "Raid repelled");
            Add("hud.raidLost", "اخترق الغزاة السور", "The wall was breached");
            Add("hud.temple", "المعبد", "Temple");
        }

        /// <summary>Localised name helper with graceful fallback.</summary>
        public static string Name(string key, string fallback)
        {
            string raw = Raw(key);
            if (raw == key || string.IsNullOrEmpty(raw)) raw = fallback;
            return Current == Language.Arabic ? ArabicShaper.Shape(raw) : raw;
        }
    }
}
