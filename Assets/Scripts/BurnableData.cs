using System.Collections.Generic;
using UnityEngine;

// Data asset describing one type of fuel
[CreateAssetMenu(fileName = "NewBurnable", menuName = "Burnables/Burnable Data")]
public class BurnableData : ScriptableObject
{
    public string displayName = "Burnable";

    [Tooltip("Seconds it takes before being burned out")]
    [Min(0.1f)] public float burnDuration = 10f;

    [Min(0f)] public float lightPower = 3f;
    [Min(0f)] public float lightRange = 8f;
    public Color lightColor = new Color(1f, 0.55f, 0.2f);

    public List<BurnEffect> effects = new List<BurnEffect>();
}
