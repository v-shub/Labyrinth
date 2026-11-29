using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MapItemUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Button selectButton;
    [SerializeField] private Button exportButton;
    [SerializeField] private Button deleteButton;

    public void Setup(string displayName, bool isDefault,
        Action onSelect, Action onExport, Action onDelete)
    {
        nameText.text = isDefault ? $"{displayName} (встроенная)" : displayName;

        selectButton.onClick.RemoveAllListeners();
        selectButton.onClick.AddListener(() => onSelect?.Invoke());

        exportButton.onClick.RemoveAllListeners();
        exportButton.onClick.AddListener(() => onExport?.Invoke());

        if (onDelete == null)
        {
            deleteButton.gameObject.SetActive(false);
        }
        else
        {
            deleteButton.gameObject.SetActive(true);
            deleteButton.onClick.RemoveAllListeners();
            deleteButton.onClick.AddListener(() => onDelete());
        }
    }
}