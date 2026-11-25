using System;
using System.Collections.Generic;

[Serializable]
public class SaveData
{
    public int version = 1;
    public int bestScore = 0;
    public List<int> unlocked = new List<int>();

    public float musicVol = 0.8f;
    public float sfxVol = 0.8f;
}
