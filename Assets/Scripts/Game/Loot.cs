using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Something the burglar can take: a jewel in a display case, or the diamond in the safe.
/// Every loot item adds itself to <see cref="All"/>, so the burglar can find the nearest one.
/// It spins slowly so it is easy to spot.
/// </summary>
public class Loot : MonoBehaviour
{
    public string displayName = "Jewels";
    public int value = 1000;

    [Tooltip("The diamond is the main target: the heist is won only with it.")]
    public bool isDiamond;

    [Tooltip("Hidden when the loot is taken (the case's glass, or the safe's door).")]
    public GameObject hideWhenTaken;

    public float spinSpeed = 60f;

    public static readonly List<Loot> All = new List<Loot>();

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Update() => transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

    public void Take()
    {
        if (hideWhenTaken != null) hideWhenTaken.SetActive(false);
        gameObject.SetActive(false);
    }
}
