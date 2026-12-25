using System.Globalization;
using System.Text.Json;

namespace Alchemy;

/// <summary>
/// Builds <c>global.consum_mid</c> (tooltip effect block above flavor <c>consum_desc</c>).
/// Drinkable elixirs need explicit lines here — empty mid only shows short <c>good_pt</c> tags
/// like "Stoneskin" without numbers or durations. Gameplay still comes from items_stats via
/// <see cref="AlchemyConsumEffects"/>.
/// </summary>
internal static class AlchemyEffectMid
{
    public static string ForProduct(AlchemyProduct product)
    {
        return product.Kind switch
        {
            AlchemyProductKind.Material or AlchemyProductKind.Scroll => "",
            _ => BuildEffectLines(product.Effects),
        };
    }

    static string BuildEffectLines(List<Dictionary<string, JsonElement>>? effects)
    {
        if (effects is null || effects.Count == 0)
            return "";

        var lines = new List<string>();
        foreach (var effect in effects)
        {
            var turns = 0;
            if (effect.TryGetValue("turns", out var turnsEl) && TryNumber(turnsEl, out var t))
                turns = (int)Math.Round(t);

            foreach (var (key, el) in effect)
            {
                if (string.Equals(key, "turns", StringComparison.OrdinalIgnoreCase))
                    continue;

                var line = FormatEffectEntry(key, el, turns);
                if (line is not null)
                    lines.Add(line);
            }
        }

        return lines.Count == 0 ? "" : string.Join("#", lines);
    }

    static string? FormatEffectEntry(string key, JsonElement el, int turns)
    {
        if (string.Equals(key, "throw_gas", StringComparison.OrdinalIgnoreCase))
            return el.ValueKind is JsonValueKind.True ? "~w~Gas cloud~/~" : null;

        if (string.Equals(key, "throw_aoe", StringComparison.OrdinalIgnoreCase) && TryNumber(el, out var aoe))
        {
            return Math.Abs(aoe - 3) < 0.01
                ? "~w~3×3~/~ area"
                : "~w~Single target~/~";
        }

        if (string.Equals(key, "spore_cloud_turns", StringComparison.OrdinalIgnoreCase))
        {
            if (el.ValueKind == JsonValueKind.Array && el.GetArrayLength() >= 2)
            {
                var lo = el[0].GetDouble();
                var hi = el[1].GetDouble();
                return $"~w~Spore cloud~/~ ({lo.ToString(CultureInfo.InvariantCulture)}–{hi.ToString(CultureInfo.InvariantCulture)} turns)";
            }

            return null;
        }

        if (string.Equals(key, "reset_allocated_attributes", StringComparison.OrdinalIgnoreCase)
            && el.ValueKind is JsonValueKind.True)
            return "~y~Respec~/~ allocated attribute points";

        if (string.Equals(key, "uses", StringComparison.OrdinalIgnoreCase) && TryNumber(el, out var uses))
            return $"~w~{Format(uses)}~/~ uses";

        if (!TryNumber(el, out var value))
            return null;

        var suffix = turns > 0 ? $" (~w~{turns}~/~ turns)" : "";
        var signed = value >= 0 ? $"+{Format(value)}" : Format(value);
        var tag = ValueTag(key, value);
        var pct = DisplayAsPercent(key);

        return key.ToLowerInvariant() switch
        {
            // Throwables / coatings
            "throw_fire_damage" => $"~o~{signed}~/~ Fire damage",
            "throw_poison_damage" => $"~g~{signed}~/~ Poison damage",
            "throw_caustic_damage" => $"~g~{signed}~/~ Caustic damage",
            "throw_ignite_turns" => $"~o~Ignite~/~ for ~w~{Format(value)}~/~ turns",
            "add_poisoning_chance" => $"~g~{signed}%~/~ Poison chance",
            "add_poisoning_duration" => $"~g~{signed}~/~ Poison duration (turns)",
            "throw_coughing_chance_pct" => $"~w~{signed}%~/~ Cough chance",
            "throw_accuracy" => $"~r~{signed}%~/~ Accuracy",
            "throw_fumble_chance" => $"~r~{signed}%~/~ Fumble chance",
            "throw_vision" => $"~r~Blurred vision~/~ ({Format(value)})",
            "throw_movement" => $"~r~{signed}~/~ Movement",
            "throw_dodge_chance" => $"~r~{signed}%~/~ Dodge chance",
            "throw_weapon_damage" => $"~r~{signed}%~/~ Weapon damage",
            "throw_debuff_turns" => $"~r~Debuff~/~ for ~w~{Format(value)}~/~ turns",
            "throw_immobilize_turns" => $"~r~Immobilize~/~ for ~w~{Format(value)}~/~ turns",
            "throw_confuse_or_stagger_chance_pct" => $"~y~{signed}%~/~ Stagger chance",
            "coat_weapon_fire_damage" => $"~o~{signed}~/~ Fire damage on weapon hits{suffix}",
            "coat_weapon_poison_damage" => $"~g~{signed}~/~ Poison damage on weapon hits{suffix}",
            "coat_weapon_hits" => $"~w~{Format(value)}~/~ Coating hits",

            // Drinkable elixirs
            "add_health_replenishment" or "add_max_health_replenish_pct" =>
                $"~{tag}~{signed}%~/~ Max Health{suffix}",
            "add_energy_replenishment" =>
                $"~bl~{signed}%~/~ Max Energy{suffix}",
            "add_health_restoration" =>
                $"~{tag}~{signed}%~/~ Health restoration{suffix}",
            "add_energy_restoration" or "add_mp_turn" =>
                $"~bl~{signed}%~/~ Energy restoration{suffix}",
            "add_health_per_turn" =>
                $"~{tag}~{signed}%~/~ Max Health per turn{suffix}",
            "add_weapon_damage" =>
                $"~{tag}~{signed}%~/~ Weapon Damage{suffix}",
            "add_magic_power" =>
                $"~{tag}~{signed}%~/~ Magic Power{suffix}",
            "add_armor_penetration" =>
                $"~{tag}~{signed}%~/~ Armor Penetration{suffix}",
            "add_crit_chance" =>
                $"~{tag}~{signed}%~/~ Crit Chance{suffix}",
            "add_crit_efficiency" =>
                $"~{tag}~{signed}%~/~ Crit Efficiency{suffix}",
            "add_healing_efficiency" =>
                $"~{tag}~{signed}%~/~ Healing Efficiency{suffix}",
            "add_bleed_resistance" =>
                $"~{tag}~{signed}%~/~ Bleed Resistance{suffix}",
            "add_physical_resistance" =>
                $"~{tag}~{signed}%~/~ Physical Resistance{suffix}",
            "add_nature_resistance" =>
                $"~{tag}~{signed}%~/~ Nature Resistance{suffix}",
            "add_magic_resistance" =>
                $"~{tag}~{signed}%~/~ Magic Resistance{suffix}",
            "add_fire_resistance" =>
                $"~{tag}~{signed}%~/~ Fire Resistance{suffix}",
            "add_frost_resistance" =>
                $"~{tag}~{signed}%~/~ Frost Resistance{suffix}",
            "add_poison_resistance" =>
                $"~{tag}~{signed}%~/~ Poison Resistance{suffix}",
            "add_intoxication_resistance" =>
                $"~{tag}~{signed}%~/~ Intoxication Resistance{suffix}",
            "add_pain_resistance" =>
                $"~{tag}~{signed}%~/~ Pain Resistance{suffix}",
            "add_pain_limit" =>
                $"~{tag}~{signed}~/~ Pain Limit{suffix}",
            "add_fatigue_resistance" =>
                $"~{tag}~{signed}%~/~ Fatigue Resistance{suffix}",
            "add_hunger_resistance" =>
                $"~{tag}~{signed}%~/~ Hunger Resistance{suffix}",
            "add_control_resistance" =>
                $"~{tag}~{signed}%~/~ Control Resistance{suffix}",
            "add_accuracy" =>
                $"~{tag}~{signed}%~/~ Accuracy{suffix}",
            "add_dodge_chance" =>
                $"~{tag}~{signed}%~/~ Dodge Chance{suffix}",
            "add_counter_chance" =>
                $"~{tag}~{signed}%~/~ Counter Chance{suffix}",
            "add_fumble_chance" =>
                $"~{tag}~{signed}%~/~ Fumble Chance{suffix}",
            "add_movement" =>
                $"~{tag}~{signed}~/~ Movement{suffix}",
            "add_bonus_vision" =>
                $"~{tag}~{signed}~/~ Vision{suffix}",
            "add_bonus_range" =>
                $"~{tag}~{signed}~/~ Range{suffix}",
            "add_max_energy" =>
                $"~bl~{signed}%~/~ Max Energy{suffix}",
            "add_experience_gain" =>
                $"~{tag}~{signed}%~/~ Experience Gain{suffix}",
            "add_intoxication" =>
                $"~{tag}~{signed}~/~ Intoxication",
            "add_pain" =>
                $"~{tag}~{signed}~/~ Pain",
            "add_thirst" =>
                $"~{tag}~{signed}~/~ Thirst",
            "add_hunger" =>
                $"~{tag}~{signed}~/~ Hunger",
            "add_morale" or "add_temporary_morale" =>
                $"~{tag}~{signed}~/~ Morale",
            "add_sanity" =>
                $"~{tag}~{signed}~/~ Sanity",
            "add_thirst_change" =>
                $"~{tag}~{signed}~/~ Thirst change{suffix}",
            "add_hunger_change" =>
                $"~{tag}~{signed}~/~ Hunger change{suffix}",
            "add_intoxication_change" =>
                $"~{tag}~{signed}~/~ Intoxication change{suffix}",
            "add_pain_change" =>
                $"~{tag}~{signed}~/~ Pain change{suffix}",
            "add_morale_change" =>
                $"~{tag}~{signed}~/~ Morale change{suffix}",
            "add_sanity_change" =>
                $"~{tag}~{signed}~/~ Sanity change{suffix}",
            "add_fatigue_change" =>
                $"~{tag}~{signed}~/~ Fatigue change{suffix}",
            "add_fatigue_gain" =>
                $"~{tag}~{signed}~/~ Fatigue gain{suffix}",
            "add_immunity_change" =>
                $"~{tag}~{signed}~/~ Immunity change{suffix}",
            "add_bodypart_condition_pct" or "add_all_bodyparts_condition_pct" =>
                $"~{tag}~{signed}%~/~ Bodypart Condition{suffix}",
            "add_bleeding_damage_reduction_pct" =>
                $"~{tag}~{signed}%~/~ Bleeding damage reduction{suffix}",
            "add_damaged_bodyparts_max_health_threshold_reduction_pct" =>
                $"~{tag}~{signed}%~/~ Damaged bodyparts max Health threshold{suffix}",
            "add_abilities_energy_cost" =>
                $"~{tag}~{signed}%~/~ Abilities Energy Cost{suffix}",
            "add_cooldowns_duration" =>
                $"~{tag}~{signed}%~/~ Cooldowns Duration{suffix}",
            "add_backfire_chance" =>
                $"~{tag}~{signed}%~/~ Backfire Chance{suffix}",
            "add_nausea_chance" =>
                $"~{tag}~{signed}%~/~ Nausea Chance{suffix}",
            "add_injury_treatment" =>
                $"~{tag}~{signed}~/~ Injury treatment{suffix}",
            "add_immunity" =>
                $"~{tag}~{signed}~/~ Immunity{suffix}",
            "add_immobilize" =>
                $"~r~Immobilize~/~ ({Format(value)} turns)",
            "add_diet_morale" =>
                $"~{tag}~{signed}~/~ Diet Morale{suffix}",
            "add_sit_morale_change" =>
                $"~{tag}~{signed}~/~ Morale change while sitting{suffix}",
            "add_sit_sanity_change" =>
                $"~{tag}~{signed}~/~ Sanity change while sitting{suffix}",
            "add_immunity_intoxication_recovery_pct" =>
                $"~{tag}~{signed}%~/~ Intoxication recovery{suffix}",

            _ when key.StartsWith("add_", StringComparison.OrdinalIgnoreCase) =>
                $"~{tag}~{signed}{(pct ? "%/~" : "~/~")} {HumanizeAddKey(key)}{suffix}",

            _ => null,
        };
    }

    static string HumanizeAddKey(string key)
    {
        var body = key["add_".Length..];
        var words = body.Split('_', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < words.Length; i++)
        {
            var w = words[i];
            words[i] = char.ToUpperInvariant(w[0]) + w[1..];
        }

        return string.Join(' ', words);
    }

    static bool DisplayAsPercent(string key)
    {
        var k = key.ToLowerInvariant();
        if (k.Contains("chance", StringComparison.Ordinal)
            || k.EndsWith("_pct", StringComparison.Ordinal)
            || k.Contains("replenish", StringComparison.Ordinal)
            || k.Contains("efficiency", StringComparison.Ordinal)
            || k.Contains("penetration", StringComparison.Ordinal)
            || k is "add_accuracy" or "add_experience_gain" or "add_weapon_damage" or "add_magic_power")
            return true;

        return false;
    }

    static bool PositiveIsBad(string key)
    {
        var k = key.ToLowerInvariant();
        return k is "add_pain" or "add_intoxication" or "add_hunger" or "add_thirst"
            or "add_fumble_chance" or "add_backfire_chance" or "add_nausea_chance"
            or "add_cooldowns_duration" or "add_abilities_energy_cost"
            || k.Contains("fatigue_change", StringComparison.Ordinal)
            || k.Contains("fatigue_gain", StringComparison.Ordinal);
    }

    static string ValueTag(string key, double value)
    {
        if (Math.Abs(value) < 0.0001)
            return "w";

        var positiveBad = PositiveIsBad(key);
        var beneficial = positiveBad ? value < 0 : value > 0;
        return beneficial ? "lg" : "r";
    }

    static bool TryNumber(JsonElement el, out double value)
    {
        switch (el.ValueKind)
        {
            case JsonValueKind.Number:
                value = el.GetDouble();
                return true;
            case JsonValueKind.String:
                return double.TryParse(el.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            case JsonValueKind.True:
                value = 1;
                return true;
            case JsonValueKind.False:
                value = 0;
                return false;
            default:
                value = 0;
                return false;
        }
    }

    static string Format(double value)
    {
        if (Math.Abs(value - Math.Round(value)) < 0.0001)
            return ((long)Math.Round(value)).ToString(CultureInfo.InvariantCulture);
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}