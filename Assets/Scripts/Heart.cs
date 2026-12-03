using UnityEngine;

public class Heart : Hazard
{
    protected override void OnHitPlayer(Health p)
    {
        JuicePass.Burst(JuicePass.Moment.Pickup, transform.position);
        p.Heal(stats.healAmount);
    }
}
