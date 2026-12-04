using UnityEngine;

// Base for gameplay effects a burnable triggers while burning.
public abstract class BurnEffect : ScriptableObject
{
    public virtual void OnIgnite(Burnable burnable) { }

    public virtual void OnBurnOut(Burnable burnable) { }
}
