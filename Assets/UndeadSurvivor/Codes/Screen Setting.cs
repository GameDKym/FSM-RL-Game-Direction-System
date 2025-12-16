using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SettingPanel : MonoBehaviour
{
    [SerializeField] private bool is16v9 = true;
    [SerializeField] private bool hasHz = false; // Hz   
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Dropdown resolutionDropdown;

    private List<Resolution> resolutions = new List<Resolution>();

    public int ResolutionIndex
    {
        get => PlayerPrefs.GetInt("ResolutionIndex", 0);
        set
        {
            PlayerPrefs.SetInt("ResolutionIndex", value);
            PlayerPrefs.Save(); //  
        }
    }

    public bool IsFullscreen
    {
        get => PlayerPrefs.GetInt("IsFullscreen", 1) == 1;
        set
        {
            PlayerPrefs.SetInt("IsFullscreen", value ? 1 : 0);
            PlayerPrefs.Save(); //  
        }
    }

    void Start()
    {
        LoadResolutions();
        ApplySettings();
    }

    /// <summary>
    /// </summary>
    void LoadResolutions()
    {
        resolutions = new List<Resolution>(Screen.resolutions);
        resolutions.Reverse();

        if (is16v9)
        {
            resolutions = resolutions.FindAll(res => Mathf.Approximately((float)res.width / res.height, 16f / 9));
        }

        if (!hasHz && resolutions.Count > 0)
        {
            List<Resolution> filteredResolutions = new List<Resolution>();
            int lastWidth = 0, lastHeight = 0;

            foreach (var res in resolutions)
            {
                if (res.width != lastWidth || res.height != lastHeight)
                {
                    filteredResolutions.Add(res);
                    lastWidth = res.width;
                    lastHeight = res.height;
                }
            }
            resolutions = filteredResolutions;
        }

        UpdateResolutionDropdown();
    }

    /// <summary>
    /// </summary>
    void UpdateResolutionDropdown()
    {
        List<string> options = new List<string>();

        foreach (var res in resolutions)
        {
            string option = $"{res.width} x {res.height}";
            if (hasHz)
            {
                option += $" {res.refreshRateRatio.value}Hz";
            }
            options.Add(option);
        }

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);

        if (ResolutionIndex < resolutions.Count)
        {
            resolutionDropdown.value = ResolutionIndex;
        }
        else
        {
            ResolutionIndex = 0;
            resolutionDropdown.value = 0;
        }

        resolutionDropdown.RefreshShownValue();
    }

    /// <summary>
    /// </summary>
    void ApplySettings()
    {
        fullscreenToggle.isOn = IsFullscreen;
        resolutionDropdown.value = ResolutionIndex;
        resolutionDropdown.RefreshShownValue();

        ApplyResolution(ResolutionIndex);
    }

    /// <summary>
    /// </summary>
    public void DropdownOptionChanged(int index)
    {
        if (index >= 0 && index < resolutions.Count)
        {
            ApplyResolution(index);
        }
    }

    /// <summary>
    /// </summary>
    void ApplyResolution(int index)
    {
        ResolutionIndex = index;
        Resolution res = resolutions[index];

        Screen.SetResolution(res.width, res.height,
            IsFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed,
            res.refreshRateRatio);
    }

    /// <summary>
    /// </summary>
    public void FullscreenToggleChanged(bool isFull)
    {
        IsFullscreen = isFull;
        Screen.fullScreenMode = isFull ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }
}
