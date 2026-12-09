using Il2Cpp;

namespace QoLFireStart;

public class FireStartManager
{
    private Panel_FireStart _instance;

    // Prefer 'free' starter. Torch and flare only counts when lit
    private string[] BestStarters = new string[]
    {
        "GEAR_Torch",
        "GEAR_FlareA",
        "GEAR_BlueFlare",
        "GEAR_MagnifyingLens",
        "GEAR_ActiveEmberBox", // Fire Pack DLC compatibility
    };

    // Exclude items that can be used another way
    private string[] WorstTinders = new string[]
    {
        "GEAR_BarkTinder",
    };

    // Exclude items that can be used another way
    private string[] WorstFuels = new string[]
    {
        "GEAR_Torch",
    };

    public void DoSelect(Panel_FireStart __instance, bool enable)
    {
        _instance = __instance;
        if (enable)
        {
            _instance.m_SelectedStarterIndex = SelectBestStarter(_instance.m_StarterList, _instance.m_SelectedStarterIndex, ComparisonFirestarter);
            _instance.m_SelectedTinderIndex = SelectBest(_instance.m_TinderList, _instance.m_SelectedTinderIndex, ComparisonTinder);
            _instance.m_SelectedFuelIndex = SelectBest(_instance.m_FuelList, _instance.m_SelectedFuelIndex, ComparisonFuel);
#if DEBUG
            MelonLoader.MelonLogger.Msg($"Starters:");
            LogOrder(_instance.m_StarterList, ComparisonFirestarter);
            MelonLoader.MelonLogger.Msg($"Starters (no firestriker):");
            LogOrder(_instance.m_StarterList, ComparisonFirestarterExcludeFirestriker);
            MelonLoader.MelonLogger.Msg($"Tinders:");
            LogOrder(_instance.m_TinderList, ComparisonTinder);
            MelonLoader.MelonLogger.Msg($"Fuels:");
            LogOrder(_instance.m_FuelList, ComparisonFuel);
#endif
        }
    }

    // Debug only
    private void LogOrder(Il2CppSystem.Collections.Generic.List<GearItem> gearList, Comparison<GearItem> comparison)
    {
        var list = new List<GearItem>();
        for (var i = 0; i < gearList.Count; i++)
        {
            list.Add(gearList[i]);
        }
            
        list.Sort(comparison);

        for (var i = 0; i < list.Count; i++)
        {
            var gear = list[i];
            if (gear == null)
            {
                MelonLoader.MelonLogger.Msg($"null");
                continue;
            }
                
            var starterChance = gear?.m_FireStarterItem?.m_FireStartSkillModifier.ToString("N0") ?? "null";
            var starterTime = gear?.m_FireStarterItem?.m_FireStartDurationModifier.ToString("N0") ?? "null";
                
            var fuelChance = gear?.m_FuelSourceItem?.m_FireStartSkillModifier.ToString("N0") ?? "null";
            var fuelTime = gear?.m_FuelSourceItem?.m_FireStartDurationModifier.ToString("N0") ?? "null";
                
            var weight = (gear.WeightKG.m_Units / 1000000f).ToString("N0");
            var fuelDuration = gear.m_FuelSourceItem?.m_BurnDurationHours.ToString("N2");
            var fuelQuality = (gear.m_FuelSourceItem?.m_BurnDurationHours ?? 0) / (gear.WeightKG.m_Units / 1000000000f);
                
            var condition = gear.CurrentHP;
                
            MelonLoader.MelonLogger.Msg(
                $"{gear.name}/{gear.DisplayName}: {starterTime}, {starterChance}% / {fuelTime}, {fuelChance}% / {weight}g, {condition}, {fuelDuration}h, {fuelQuality}");
        }
            
        MelonLoader.MelonLogger.Msg($"");
    }

    // If there is just one firestriker and it's condition <= 2, it has to be excluded
    // It's torch missclick keeper at Interloper or higher
    private int SelectBestStarter(
        Il2CppSystem.Collections.Generic.List<GearItem> list,
        int startIndex,
        Comparison<GearItem> comparison)
    {
        GearItem firestrikerGear = null;
        for (var i = 0; i < list.Count; i++)
        {
            var gear = list[i];
            if (gear.name == "GEAR_Firestriker")
            {
                if (firestrikerGear == null)
                {
                    firestrikerGear = gear;
                }
                else
                {
                    // more than one; generic algorithm
                    return SelectBest(list, startIndex, comparison);
                }
            }

            if (gear.name == "GEAR_PackMatches")
            {
                // Not interloper
                return SelectBest(list, startIndex, comparison);
            }
        }

        if (firestrikerGear == null || !CanBreak(firestrikerGear))
        {
            // no firestrikers; 
            return SelectBest(list, startIndex, comparison);
        }
            
        return SelectBest(list, startIndex, ComparisonFirestarterExcludeFirestriker);
    }

    private bool CanBreak(GearItem firestrikerGear) =>
        firestrikerGear.CurrentHP < 3.999;

    private int SelectBest(
        Il2CppSystem.Collections.Generic.List<GearItem> list,
        int startIndex,
        Comparison<GearItem> comparison)
    {
        if (list.Count == 0)
        {
            return 0;
        }
        
        var index = startIndex;
        if (index >= list.Count)
        {
            index = 0;
        }
            
        var selectedGear = list[index];
        for (var i = 0; i < list.Count; i++)
        {
            var gear = list[i];
            if (comparison(selectedGear, gear) > 0)
            {
                index = i;
                selectedGear = gear;
            }
        }

        return index;
    }

    private int ComparisonFirestarterExcludeFirestriker(GearItem a, GearItem b)
    {

        // firestriker at 2% shouldn't be used. It's torch missclick keeper at Interloper or higher
        if (a.name == "GEAR_Firestriker")
        {
            return 1;
        }

        if (b.name == "GEAR_Firestriker")
        {
            return -1;
        }

        return ComparisonFirestarter(a, b);
    }

    private int ComparisonFirestarter(GearItem a, GearItem b)
    {
        // Fire start chance
        var aFireChance = (int)a.m_FireStarterItem.m_FireStartSkillModifier;
        // Fire start duration. Lower = better
        var aFireTime = -(int)a.m_FireStarterItem.m_FireStartDurationModifier;
        // Is available (only Magnifying Lens for now)
        var aAvailable = (a.m_FireStarterItem == null || !a.m_FireStarterItem.m_RequiresSunLight || _instance.HasDirectSunlight()) ? 1 : 0;
        // Is in favorites list ('free' fire source)
        var aFavor = BestStarters.Contains(a.name) ? 1 : 0;
        // To select worst firestriker
        var aCondition = (int)a.CurrentHP;
            
        var bFireChance = (int)b.m_FireStarterItem.m_FireStartSkillModifier;
        var bFireTime = -(int)b.m_FireStarterItem.m_FireStartDurationModifier;
        var bAvailable = (b.m_FireStarterItem == null || !b.m_FireStarterItem.m_RequiresSunLight || _instance.HasDirectSunlight()) ? 1 : 0;
        var bFavor = BestStarters.Contains(b.name) ? 1 : 0;
        var bCondition = (int)b.CurrentHP;
        return (bAvailable - aAvailable) * 10000000   // Sort out Magnifying lens when it is unavailable
               + (bFavor - aFavor) * 1000000          // Prefer 'free' starters
               + (bFireChance - aFireChance) * 10000  // Then prefer highest chance
               + (bFireTime - aFireTime) * 100        // Then prefer shortest start (torch better than magnifying lens)
               + (aCondition - bCondition);           // Then by condition (firestriker)
    }

    private int ComparisonTinder(GearItem a, GearItem b)
    {
        if (a == null)
        {
            return -1;
        }
            
        if (b == null)
        {
            return 1;
        }
            
        // Sort by reversed name so Tinder would be first in list. Just to make stable output
        var nameDiff = 0;
        var i = 0;
        while (i < a.name.Length && i < b.name.Length && Math.Abs(nameDiff) < 100000)
        {
            nameDiff = nameDiff * 100 + b.name[i] - a.name[i];
            ++i;
        }
            
        // Sort out tinder with several usages (birchbark)
        var aWorst = WorstTinders.Contains(a.name) ? 1 : 0;
        var bWorst = WorstTinders.Contains(b.name) ? 1 : 0;

        // Get weight
        var aWeigth = (int)a.WeightKG.m_Units;
        var bWeigth = (int)b.WeightKG.m_Units;
            
        return (aWorst - bWorst) * 1000000000       // Sort out birchbark
               + (aWeigth - bWeigth)                // Then prefer lowest weight (tinder over paper)
               + nameDiff;                          // Then by name
    }

    private int ComparisonFuel(GearItem a, GearItem b)
    {
        if (a == null)
        {
            return -1;
        }
            
        if (b == null)
        {
            return 1;
        }
            
        // Check if it is incomplete research book
        var aIncomplete = (a.m_ResearchItem != null && !a.m_ResearchItem.IsResearchComplete());
        var bIncomplete = (b.m_ResearchItem != null && !b.m_ResearchItem.IsResearchComplete());
        if (aIncomplete != bIncomplete)
        {
            return aIncomplete ? 1 : -1;
        }

        // fire start chance
        var aChance = (int)a.m_FuelSourceItem.m_FireStartSkillModifier;
        // Fire start duration. Lower = better
        var aTime = -(int)a.m_FuelSourceItem.m_FireStartDurationModifier;
        // Burn hours / weight. To prefer start with worst weight ratio 
        var aRatio = (int)(10 * a.m_FuelSourceItem.m_BurnDurationHours / (a.WeightKG.m_Units/ 1000000000f));
        // Sort out fuel with several usages (torches)
        var aWorst = WorstFuels.Contains(a.name) ? 1 : 0;
        // Select worst torch
        var aCondition = (int)a.CurrentHP;
            
        var bChance = (int)b.m_FuelSourceItem.m_FireStartSkillModifier;
        var bTime = -(int)b.m_FuelSourceItem.m_FireStartDurationModifier;
        var bRatio = (int)(10 * b.m_FuelSourceItem.m_BurnDurationHours / (b.WeightKG.m_Units/ 1000000000f));
        var bWorst = WorstFuels.Contains(b.name) ? 1 : 0;
        var bCondition = (int)b.CurrentHP;
        return (bChance - aChance) * 10000000           // Prefer best chance
               + (bTime - aTime) * 100000               // Then best start duration
               + (aWorst - bWorst) * 10000              // Then sort out torch
               + (aCondition - bCondition) * 100        // Then by condition (torch)
               + (aRatio - bRatio);                     // Then lowest quality (stick over cedar wood)
    }
}