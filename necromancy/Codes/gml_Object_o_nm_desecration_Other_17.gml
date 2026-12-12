if instance_exists(owner)
{
    var _wil = owner.WIL
    var _base = clamp(8 + floor(_wil / 5), 8, 20)
    var _dmg = max(1, math_round((_base * owner.Magic_Power) * 0.01))
    ds_map_replace(data, "Hit_Chance", (75 + (1.5 * owner.PRC)))
    ds_map_replace(data, "Unholy_Damage", _dmg)
    ds_map_replace(data, "Unholy_Damage2", math_round(_dmg / 4))
}
event_inherited()
