using System.Collections.Generic;

// Seviye kartlarının adları ve kısa açıklamaları (menüde de kullanılabilsin diye
// kart varlıklarından bağımsız) ve kart koleksiyonu: her kartın kaç kez görüldüğü
// ve seçildiği CareerStats'te tutulur. Evrim kartları Codex'te ayrıca listelenir.
public static class CardCatalog
{
    public const string SeenPrefix = "card_seen_";
    public const string PickedPrefix = "card_pick_";

    private static List<UpgradeCardData.UpgradeType> collectible;

    // Koleksiyondaki kartlar (evrimler hariç), oyundaki sırayla
    public static IReadOnlyList<UpgradeCardData.UpgradeType> Collectible
    {
        get
        {
            if (collectible == null)
            {
                collectible = new List<UpgradeCardData.UpgradeType>();

                foreach (UpgradeCardData.UpgradeType type in System.Enum.GetValues(typeof(UpgradeCardData.UpgradeType)))
                {
                    if (!WeaponEvolutions.IsEvolution(type))
                        collectible.Add(type);
                }
            }

            return collectible;
        }
    }

    public static int Seen(UpgradeCardData.UpgradeType type) => CareerStats.Get(SeenPrefix + type);

    public static int Picked(UpgradeCardData.UpgradeType type) => CareerStats.Get(PickedPrefix + type);

    public static bool IsDiscovered(UpgradeCardData.UpgradeType type) => Seen(type) > 0;

    public static int DiscoveredCount
    {
        get
        {
            int count = 0;

            foreach (UpgradeCardData.UpgradeType type in Collectible)
            {
                if (IsDiscovered(type))
                    count++;
            }

            return count;
        }
    }

    // Kart ekranı çağırır
    public static void RecordSeen(UpgradeCardData.UpgradeType type)
    {
        if (!WeaponEvolutions.IsEvolution(type))
            CareerStats.Add(SeenPrefix + type, 1);
    }

    public static void RecordPicked(UpgradeCardData.UpgradeType type)
    {
        if (!WeaponEvolutions.IsEvolution(type))
            CareerStats.Add(PickedPrefix + type, 1);
    }

    // ==================================
    // ADLAR
    // ==================================

    public static string Name(UpgradeCardData.UpgradeType type)
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.Damage: return Loc.Pick("HASAR ARTIŞI", "DAMAGE UP");
            case UpgradeCardData.UpgradeType.FireRate: return Loc.Pick("ATEŞ HIZI", "FIRE RATE");
            case UpgradeCardData.UpgradeType.MaxHealth: return Loc.Pick("MAKSİMUM CAN", "MAX HEALTH");
            case UpgradeCardData.UpgradeType.BulletSpeed: return Loc.Pick("MERMİ HIZI", "BULLET SPEED");
            case UpgradeCardData.UpgradeType.CriticalChance: return Loc.Pick("KRİTİK VURUŞ", "CRITICAL HIT");
            case UpgradeCardData.UpgradeType.Piercing: return Loc.Pick("DELİCİ MERMİ", "PIERCING BULLET");
            case UpgradeCardData.UpgradeType.ExtraBullet: return Loc.Pick("ÇOKLU ATIŞ", "MULTI SHOT");
            case UpgradeCardData.UpgradeType.ExplosiveBullet: return Loc.Pick("PATLAYICI MERMİ", "EXPLOSIVE BULLET");
            case UpgradeCardData.UpgradeType.FreezeBullet: return Loc.Pick("DONDURUCU MERMİ", "FREEZE BULLET");
            case UpgradeCardData.UpgradeType.BurnBullet: return Loc.Pick("YAKICI MERMİ", "BURN BULLET");
            case UpgradeCardData.UpgradeType.ChainLightning: return Loc.Pick("ZİNCİR YILDIRIM", "CHAIN LIGHTNING");
            case UpgradeCardData.UpgradeType.ShieldBreaker: return Loc.Pick("KALKAN KIRICI", "SHIELD BREAKER");
            case UpgradeCardData.UpgradeType.SplitStopper: return Loc.Pick("BÖLÜNME ENGELİ", "SPLIT STOPPER");
            case UpgradeCardData.UpgradeType.BossHunter: return Loc.Pick("BOSS AVCISI", "BOSS HUNTER");
            case UpgradeCardData.UpgradeType.Regeneration: return Loc.Pick("YENİLENME", "REGENERATION");
            case UpgradeCardData.UpgradeType.Lifesteal: return Loc.Pick("CAN EMİCİ", "LIFESTEAL");
            case UpgradeCardData.UpgradeType.Armor: return Loc.Pick("ZIRH", "ARMOR");
            case UpgradeCardData.UpgradeType.GoldRush: return Loc.Pick("ALTIN AKINI", "GOLD RUSH");
            case UpgradeCardData.UpgradeType.Luck: return Loc.Pick("ŞANS", "LUCK");
            case UpgradeCardData.UpgradeType.Execute: return Loc.Pick("İNFAZ", "EXECUTE");
            case UpgradeCardData.UpgradeType.IceBreaker: return Loc.Pick("BUZ KIRAN", "ICEBREAKER");
            case UpgradeCardData.UpgradeType.Kindling: return Loc.Pick("KÖRÜK", "STOKE");
            case UpgradeCardData.UpgradeType.EliteHunter: return Loc.Pick("ELİT AVCISI", "ELITE HUNTER");
            case UpgradeCardData.UpgradeType.Ruthless: return Loc.Pick("ACIMASIZ", "RUTHLESS");
            case UpgradeCardData.UpgradeType.Retaliation: return Loc.Pick("İNTİKAM", "RETALIATION");
            case UpgradeCardData.UpgradeType.SwarmHunter: return Loc.Pick("SÜRÜ AVCISI", "SWARM HUNTER");
            case UpgradeCardData.UpgradeType.BlackMarket: return Loc.Pick("KARABORSA", "BLACK MARKET");
            case UpgradeCardData.UpgradeType.SlowTime: return Loc.Pick("AĞIR ZAMAN", "SLOW TIME");
            case UpgradeCardData.UpgradeType.Quartermaster: return Loc.Pick("EŞYA USTASI", "QUARTERMASTER");
            case UpgradeCardData.UpgradeType.EmergencyRepair: return Loc.Pick("ACİL TAMİR", "EMERGENCY REPAIR");
            case UpgradeCardData.UpgradeType.SecondThoughts: return Loc.Pick("YENİDEN DÜŞÜN", "SECOND THOUGHTS");
            case UpgradeCardData.UpgradeType.Ricochet: return Loc.Pick("SEKME", "RICOCHET");
            case UpgradeCardData.UpgradeType.Berserk: return Loc.Pick("ÖFKE", "BERSERK");
            case UpgradeCardData.UpgradeType.WoundedHunter: return Loc.Pick("YARALI AV", "WOUNDED PREY");
            case UpgradeCardData.UpgradeType.Shockwave: return Loc.Pick("ŞOK DALGASI", "SHOCKWAVE");
            case UpgradeCardData.UpgradeType.Stun: return Loc.Pick("SERSEMLETME", "STUN");
            case UpgradeCardData.UpgradeType.ComboMaster: return Loc.Pick("KOMBO USTASI", "COMBO MASTER");
            case UpgradeCardData.UpgradeType.FirstStrike: return Loc.Pick("İLK DARBE", "FIRST STRIKE");
            case UpgradeCardData.UpgradeType.Bloodlust: return Loc.Pick("KAN COŞKUSU", "BLOODLUST");
            case UpgradeCardData.UpgradeType.Barrier: return Loc.Pick("BARİYER", "BARRIER");
            case UpgradeCardData.UpgradeType.CorpseExplosion: return Loc.Pick("PATLAYAN CESET", "CORPSE EXPLOSION");
            case UpgradeCardData.UpgradeType.ChillAura: return Loc.Pick("BUZ AURASI", "CHILL AURA");
            case UpgradeCardData.UpgradeType.BigBullets: return Loc.Pick("İRİ MERMİ", "BIG BULLETS");
            case UpgradeCardData.UpgradeType.DoubleTap: return Loc.Pick("ÇİFT ATIŞ", "DOUBLE TAP");
            case UpgradeCardData.UpgradeType.Wisdom: return Loc.Pick("BİLGELİK", "WISDOM");
            case UpgradeCardData.UpgradeType.Vulnerability: return Loc.Pick("KIRILGANLIK", "VULNERABILITY");
            case UpgradeCardData.UpgradeType.Thunder: return Loc.Pick("GÖK GÜRÜLTÜSÜ", "THUNDER");
            case UpgradeCardData.UpgradeType.LongShot: return Loc.Pick("UZAK ATIŞ", "LONG SHOT");
            case UpgradeCardData.UpgradeType.PointBlank: return Loc.Pick("YAKIN ATIŞ", "POINT BLANK");
            case UpgradeCardData.UpgradeType.Grenade: return Loc.Pick("EL BOMBASI", "GRENADE");
            case UpgradeCardData.UpgradeType.Blades: return Loc.Pick("DÖNEN BIÇAKLAR", "SPINNING BLADES");
            case UpgradeCardData.UpgradeType.Mines: return Loc.Pick("MAYIN", "MINES");
            case UpgradeCardData.UpgradeType.Turret: return Loc.Pick("TARET", "TURRET");
            case UpgradeCardData.UpgradeType.Rocket: return Loc.Pick("GÜDÜMLÜ ROKET", "HOMING ROCKET");
            case UpgradeCardData.UpgradeType.Laser: return Loc.Pick("LAZER IŞINI", "LASER BEAM");
            case UpgradeCardData.UpgradeType.Boomerang: return Loc.Pick("BUMERANG", "BOOMERANG");
            case UpgradeCardData.UpgradeType.Adrenaline: return Loc.Pick("ADRENALİN", "ADRENALINE");
            case UpgradeCardData.UpgradeType.Overcharge: return Loc.Pick("TAM GÜÇ", "OVERCHARGE");
            case UpgradeCardData.UpgradeType.Poison: return Loc.Pick("ZEHİR BULUTU", "POISON CLOUD");
            case UpgradeCardData.UpgradeType.Flamethrower: return Loc.Pick("ALEV PÜSKÜRTÜCÜ", "FLAMETHROWER");
            case UpgradeCardData.UpgradeType.Vortex: return Loc.Pick("GİRDAP", "VORTEX");
            case UpgradeCardData.UpgradeType.Airstrike: return Loc.Pick("HAVA DESTEĞİ", "AIRSTRIKE");
            case UpgradeCardData.UpgradeType.Focus: return Loc.Pick("ODAK", "FOCUS");
            case UpgradeCardData.UpgradeType.RepulseCooldown: return Loc.Pick("HIZLI DALGA", "QUICK PULSE");
            case UpgradeCardData.UpgradeType.RepulseDamage: return Loc.Pick("SARSICI DALGA", "CONCUSSIVE PULSE");
            case UpgradeCardData.UpgradeType.CurseGlassCannon: return Loc.Pick("CAM TOP", "GLASS CANNON");
            case UpgradeCardData.UpgradeType.CurseFrenzy: return Loc.Pick("ÇILGIN TETİK", "FRENZY");
            case UpgradeCardData.UpgradeType.CurseGreed: return Loc.Pick("AÇGÖZLÜLÜK", "GREED");
            case UpgradeCardData.UpgradeType.CurseGambler: return Loc.Pick("KUMARBAZ", "GAMBLER");
            case UpgradeCardData.UpgradeType.CurseHorde: return Loc.Pick("KALABALIK ÇAĞRISI", "CALL OF THE HORDE");
            case UpgradeCardData.UpgradeType.CurseBloodPact: return Loc.Pick("KAN PAKTI", "BLOOD PACT");
        }

        WeaponEvolutions.Evolution evolution = WeaponEvolutions.Find(type);
        return evolution != null ? evolution.Title : type.ToString();
    }

    // ==================================
    // KISA AÇIKLAMALAR (koleksiyon ekranı)
    // ==================================

    public static string Summary(UpgradeCardData.UpgradeType type)
    {
        switch (type)
        {
            case UpgradeCardData.UpgradeType.Damage: return Loc.Pick("Silah hasarını artırır.", "Increases weapon damage.");
            case UpgradeCardData.UpgradeType.FireRate: return Loc.Pick("Daha hızlı ateş edersin.", "Fire faster.");
            case UpgradeCardData.UpgradeType.MaxHealth: return Loc.Pick("Maksimum canı artırır.", "Increases max health.");
            case UpgradeCardData.UpgradeType.BulletSpeed: return Loc.Pick("Mermiler daha hızlı uçar.", "Bullets fly faster.");
            case UpgradeCardData.UpgradeType.CriticalChance: return Loc.Pick("Kritik vuruş şansı.", "Critical hit chance.");
            case UpgradeCardData.UpgradeType.Piercing: return Loc.Pick("Mermiler düşmanları deler.", "Bullets pierce enemies.");
            case UpgradeCardData.UpgradeType.ExtraBullet: return Loc.Pick("Mermi başı hasarı katlar.", "Multiplies damage per bullet.");
            case UpgradeCardData.UpgradeType.ExplosiveBullet: return Loc.Pick("Mermiler çarptığı yerde patlar.", "Bullets explode on impact.");
            case UpgradeCardData.UpgradeType.FreezeBullet: return Loc.Pick("Mermiler düşmanı yavaşlatır.", "Bullets slow enemies.");
            case UpgradeCardData.UpgradeType.BurnBullet: return Loc.Pick("Mermiler düşmanı yakar.", "Bullets set enemies on fire.");
            case UpgradeCardData.UpgradeType.ChainLightning: return Loc.Pick("İsabetten yıldırım sıçrar.", "Hits release jumping lightning.");
            case UpgradeCardData.UpgradeType.ShieldBreaker: return Loc.Pick("Kalkanlara fazla hasar.", "Extra damage to shields.");
            case UpgradeCardData.UpgradeType.SplitStopper: return Loc.Pick("Bölünenler bölünmeyebilir.", "Splitters may not split.");
            case UpgradeCardData.UpgradeType.BossHunter: return Loc.Pick("Bosslara fazla hasar.", "Extra damage to bosses.");
            case UpgradeCardData.UpgradeType.Regeneration: return Loc.Pick("Düzenli can yenilenmesi.", "Regenerate health over time.");
            case UpgradeCardData.UpgradeType.Lifesteal: return Loc.Pick("Öldürmelerden can kazanma şansı.", "Chance to heal on kill.");
            case UpgradeCardData.UpgradeType.Armor: return Loc.Pick("Alınan hasar azalır.", "Reduces damage taken.");
            case UpgradeCardData.UpgradeType.GoldRush: return Loc.Pick("Oyun içinde daha çok altın.", "More gold this run.");
            case UpgradeCardData.UpgradeType.Luck: return Loc.Pick("Eşyalar daha sık düşer.", "Pickups drop more often.");
            case UpgradeCardData.UpgradeType.Execute: return Loc.Pick("Canı azalan düşman anında ölür.", "Low-health enemies die instantly.");
            case UpgradeCardData.UpgradeType.IceBreaker: return Loc.Pick("Yavaşlamış düşmana fazla hasar.", "Extra damage to slowed enemies.");
            case UpgradeCardData.UpgradeType.Kindling: return Loc.Pick("Yanan düşmana fazla hasar.", "Extra damage to burning enemies.");
            case UpgradeCardData.UpgradeType.EliteHunter: return Loc.Pick("Elit düşmana fazla hasar.", "Extra damage to elites.");
            case UpgradeCardData.UpgradeType.Ruthless: return Loc.Pick("Kritik vuruşlar daha çok vurur.", "Critical hits hit harder.");
            case UpgradeCardData.UpgradeType.Retaliation: return Loc.Pick("Hasar alınca etrafa patlama.", "Blast around you when hit.");
            case UpgradeCardData.UpgradeType.SwarmHunter: return Loc.Pick("Etrafındaki düşman arttıkça hasar artar.", "More damage the more enemies around you.");
            case UpgradeCardData.UpgradeType.BlackMarket: return Loc.Pick("Oyun içi dükkan ucuzlar.", "Cheaper run shop.");
            case UpgradeCardData.UpgradeType.SlowTime: return Loc.Pick("Düşmanlar yavaşlar.", "Enemies move slower.");
            case UpgradeCardData.UpgradeType.Quartermaster: return Loc.Pick("Eşyalar daha uzun ve güçlü etki eder.", "Pickups last longer and heal more.");
            case UpgradeCardData.UpgradeType.EmergencyRepair: return Loc.Pick("Can azalınca bir kez dolar.", "Heals once when health runs low.");
            case UpgradeCardData.UpgradeType.SecondThoughts: return Loc.Pick("Kart ekranında fazladan ücretsiz yenileme.", "Extra free rerolls on the card screen.");
            case UpgradeCardData.UpgradeType.Ricochet: return Loc.Pick("Mermiler başka düşmana seker.", "Bullets bounce to another enemy.");
            case UpgradeCardData.UpgradeType.Berserk: return Loc.Pick("Can azaldıkça hasar artar.", "More damage at low health.");
            case UpgradeCardData.UpgradeType.WoundedHunter: return Loc.Pick("Yaralı düşmana fazla hasar.", "Extra damage to wounded enemies.");
            case UpgradeCardData.UpgradeType.Shockwave: return Loc.Pick("Aralıklarla etrafa şok dalgası.", "Periodic shockwave around you.");
            case UpgradeCardData.UpgradeType.Stun: return Loc.Pick("İsabetler sersemletebilir.", "Hits can stun.");
            case UpgradeCardData.UpgradeType.ComboMaster: return Loc.Pick("Kombo daha uzun sürer.", "Combos last longer.");
            case UpgradeCardData.UpgradeType.FirstStrike: return Loc.Pick("Canı tam düşmana fazla hasar.", "Extra damage to full-health enemies.");
            case UpgradeCardData.UpgradeType.Bloodlust: return Loc.Pick("Öldürdükçe ateş hızı artar.", "Kills boost fire rate.");
            case UpgradeCardData.UpgradeType.Barrier: return Loc.Pick("Bir vuruşu emen bariyer.", "A barrier that blocks one hit.");
            case UpgradeCardData.UpgradeType.CorpseExplosion: return Loc.Pick("Ölen düşmanlar patlayabilir.", "Slain enemies may explode.");
            case UpgradeCardData.UpgradeType.ChillAura: return Loc.Pick("Yakındaki düşmanlar yavaşlar.", "Nearby enemies are slowed.");
            case UpgradeCardData.UpgradeType.BigBullets: return Loc.Pick("Mermiler büyür.", "Bigger bullets.");
            case UpgradeCardData.UpgradeType.DoubleTap: return Loc.Pick("İkinci atış şansı.", "Chance for a second shot.");
            case UpgradeCardData.UpgradeType.Wisdom: return Loc.Pick("Daha fazla tecrübe.", "More experience.");
            case UpgradeCardData.UpgradeType.Vulnerability: return Loc.Pick("Vurulan düşman fazla hasar alır.", "Hit enemies take more damage.");
            case UpgradeCardData.UpgradeType.Thunder: return Loc.Pick("Aralıklarla yıldırım düşer.", "Lightning strikes periodically.");
            case UpgradeCardData.UpgradeType.LongShot: return Loc.Pick("Uzaktaki düşmana fazla hasar.", "Extra damage to distant enemies.");
            case UpgradeCardData.UpgradeType.PointBlank: return Loc.Pick("Yakındaki düşmana fazla hasar.", "Extra damage to close enemies.");
            case UpgradeCardData.UpgradeType.Grenade: return Loc.Pick("Aralıklarla kalabalığa el bombası atar.", "Periodically throws a grenade into crowds.");
            case UpgradeCardData.UpgradeType.Blades: return Loc.Pick("Etrafında dönen bıçaklar yaklaşan düşmanları keser.", "Blades orbit you and cut enemies that get close.");
            case UpgradeCardData.UpgradeType.Mines: return Loc.Pick("Düşmanların yoluna basınca patlayan mayınlar bırakır.", "Drops mines in the enemies' path that explode on contact.");
            case UpgradeCardData.UpgradeType.Turret: return Loc.Pick("Önüne kurulan taret en yakın düşmana ateş eder.", "A turret in front of you shoots the nearest enemy.");
            case UpgradeCardData.UpgradeType.Rocket: return Loc.Pick("Canı en yüksek düşmana güdümlü roket atar.", "Fires homing rockets at the toughest enemy.");
            case UpgradeCardData.UpgradeType.Laser: return Loc.Pick("Ekranı boydan boya geçen lazer, yolundaki herkesi yakar.", "A screen-wide laser burns everything in its path.");
            case UpgradeCardData.UpgradeType.Boomerang: return Loc.Pick("Fırlatılan bumerang gidip gelirken düşmanları keser.", "A thrown boomerang cuts enemies on the way out and back.");
            case UpgradeCardData.UpgradeType.Adrenaline: return Loc.Pick("Hasar alınca kısa süre çok daha hızlı ateş edersin.", "Taking damage briefly boosts your fire rate.");
            case UpgradeCardData.UpgradeType.Overcharge: return Loc.Pick("Canın yüksekken mermilerin fazla hasar verir.", "Bullets deal extra damage while your health is high.");
            case UpgradeCardData.UpgradeType.Poison: return Loc.Pick("Kalabalığa zehirli bulut bırakır, içindekiler hasar alır.", "Drops a poison cloud on crowds that damages enemies inside.");
            case UpgradeCardData.UpgradeType.Flamethrower: return Loc.Pick("Yaklaşan düşmanlara alev püskürtüp onları tutuşturur.", "Sprays fire at nearby enemies and sets them ablaze.");
            case UpgradeCardData.UpgradeType.Vortex: return Loc.Pick("Düşmanları içine çekip yavaşlatan ve hasar veren girdap.", "A vortex that pulls in, slows and damages enemies.");
            case UpgradeCardData.UpgradeType.Airstrike: return Loc.Pick("Uçak geçip düşmanların üstüne bomba yağdırır.", "A plane flies over and bombs the enemies.");
            case UpgradeCardData.UpgradeType.Focus: return Loc.Pick("Hasar almadıkça ateş hızın giderek artar.", "Fire rate builds up while you avoid damage.");
            case UpgradeCardData.UpgradeType.RepulseCooldown: return Loc.Pick("İtme dalgası daha sık hazır olur.", "Repulse is ready more often.");
            case UpgradeCardData.UpgradeType.RepulseDamage: return Loc.Pick("İtme dalgası savurduğu düşmanlara hasar verir ve genişler.", "Repulse damages the enemies it knocks back and reaches further.");
            case UpgradeCardData.UpgradeType.CurseGlassCannon: return Loc.Pick("Lanetli: çok daha fazla hasar, ama maksimum can düşer.", "Cursed: much more damage, but lower max health.");
            case UpgradeCardData.UpgradeType.CurseFrenzy: return Loc.Pick("Lanetli: ateş hızı artar, ama iyileşme yarıya iner.", "Cursed: faster fire rate, but healing is halved.");
            case UpgradeCardData.UpgradeType.CurseGreed: return Loc.Pick("Lanetli: daha çok altın ve tecrübe, ama daha çok hasar alırsın.", "Cursed: more gold and XP, but you take more damage.");
            case UpgradeCardData.UpgradeType.CurseGambler: return Loc.Pick("Lanetli: kritik vuruşlar çok güçlenir, ama kritik olmayan mermiler zayıflar.", "Cursed: critical hits get much stronger, but normal bullets get weaker.");
            case UpgradeCardData.UpgradeType.CurseHorde: return Loc.Pick("Lanetli: daha çok tecrübe ve altın, ama düşmanlar daha sık gelir.", "Cursed: more XP and gold, but enemies come more often.");
            case UpgradeCardData.UpgradeType.CurseBloodPact: return Loc.Pick("Lanetli: hasar ve ateş hızı artar, ama canın yavaşça erir.", "Cursed: more damage and fire rate, but your health slowly drains.");
        }

        WeaponEvolutions.Evolution evolution = WeaponEvolutions.Find(type);
        return evolution != null ? evolution.Description : string.Empty;
    }
}
