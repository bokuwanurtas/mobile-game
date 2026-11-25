using UnityEngine;
using UnityEngine.UI;

public class VolumeSlider : MonoBehaviour
{
    public Slider slider;
    public bool isMusic = true;

    void Start()
    {
        if (isMusic)
        {
            slider.SetValueWithoutNotify(
                SaveManager.instance.data.musicVol);
        }
        else
        {
            slider.SetValueWithoutNotify(
                SaveManager.instance.data.sfxVol);
        }
    }

    public void OnChanged(float value)
    {
        if (isMusic)
        {
            SaveManager.instance.SetMusicVolume(value);
        }
        else
        {
            SaveManager.instance.SetSFXVolume(value);
        }
    }
}