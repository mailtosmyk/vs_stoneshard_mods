event_inherited()
var _bonus = 0
if instance_exists(owner)
{
    var _wil = owner.WIL
    var _base = clamp(8 + floor(_wil / 5), 8, 20)
    var _dmg = max(1, math_round((_base * owner.Magic_Power) * 0.01))
    _bonus = math_round(_dmg / 4)
}
with (target)
{
    ds_map_clear(other.data)
    ds_map_add(other.data, "Unholy_Damage", _bonus)
}
