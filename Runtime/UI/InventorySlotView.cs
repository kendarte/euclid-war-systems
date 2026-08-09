using System;
using EuclidWar.Systems.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace EuclidWar.Systems.UI
{
    public class InventorySlotView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private Text quantityText;
        [SerializeField] private GameObject equippedMarker;
        [SerializeField] private GameObject selectedMarker;

        private int slotIndex;
        private Action<int> selectCallback;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(Select);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(Select);
        }

        public void Bind(int index, InventoryEntry entry, bool selected, bool equipped, Action<int> callback)
        {
            slotIndex = index;
            selectCallback = callback;
            bool occupied = entry != null && !entry.IsEmpty;

            if (icon != null)
            {
                icon.enabled = occupied && entry.Item.Icon != null;
                icon.sprite = occupied ? entry.Item.Icon : null;
            }

            if (quantityText != null)
            {
                quantityText.text = occupied && entry.Quantity > 1 ? entry.Quantity.ToString() : string.Empty;
            }

            if (equippedMarker != null) equippedMarker.SetActive(occupied && equipped);
            if (selectedMarker != null) selectedMarker.SetActive(selected);
            if (button != null) button.interactable = occupied;
        }

        public void Focus()
        {
            if (button != null && button.interactable) button.Select();
        }

        private void Select()
        {
            if (selectCallback != null) selectCallback(slotIndex);
        }
    }
}
