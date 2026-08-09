using System.Collections.Generic;
using EuclidWar.Systems.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace EuclidWar.Systems.UI
{
    public class ClassicInventoryMenu : MonoBehaviour
    {
        [Header("Inventory")]
        [SerializeField] private InventoryManager inventory;
        [SerializeField] private GameObject itemUser;

        [Header("Menu Root")]
        [SerializeField] private CanvasGroup menuCanvas;
        [SerializeField] private Transform slotContainer;
        [SerializeField] private InventorySlotView slotPrefab;

        [Header("Details")]
        [SerializeField] private Text itemNameText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text statusText;

        [Header("Commands")]
        [SerializeField] private Button useButton;
        [SerializeField] private Button equipButton;
        [SerializeField] private Button examineButton;
        [SerializeField] private Button combineButton;
        [SerializeField] private Button discardButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private ItemExamineViewer examineViewer;

        [Header("Input and Pause")]
        [SerializeField] private KeyCode toggleKey = KeyCode.Tab;
        [SerializeField] private KeyCode cancelKey = KeyCode.Escape;
        [SerializeField] private bool pauseGame = true;
        [Tooltip("Add the first-person controller and weapon input driver here.")]
        [SerializeField] private List<MonoBehaviour> behavioursToDisable = new List<MonoBehaviour>();

        private readonly List<InventorySlotView> slotViews = new List<InventorySlotView>();
        private readonly List<bool> previousBehaviourStates = new List<bool>();
        private int selectedSlot = -1;
        private int combineSourceSlot = -1;
        private float previousTimeScale = 1f;
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisible;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (inventory == null) inventory = GetComponentInParent<InventoryManager>();
            if (itemUser == null && inventory != null) itemUser = inventory.gameObject;
            SetCanvasVisible(false);
        }

        private void OnEnable()
        {
            if (inventory != null) inventory.OnInventoryChanged.AddListener(Refresh);
            if (useButton != null) useButton.onClick.AddListener(UseSelected);
            if (equipButton != null) equipButton.onClick.AddListener(EquipSelected);
            if (examineButton != null) examineButton.onClick.AddListener(ExamineSelected);
            if (combineButton != null) combineButton.onClick.AddListener(CombineSelected);
            if (discardButton != null) discardButton.onClick.AddListener(DiscardSelected);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            if (inventory != null) inventory.OnInventoryChanged.RemoveListener(Refresh);
            if (useButton != null) useButton.onClick.RemoveListener(UseSelected);
            if (equipButton != null) equipButton.onClick.RemoveListener(EquipSelected);
            if (examineButton != null) examineButton.onClick.RemoveListener(ExamineSelected);
            if (combineButton != null) combineButton.onClick.RemoveListener(CombineSelected);
            if (discardButton != null) discardButton.onClick.RemoveListener(DiscardSelected);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (IsOpen) Close();
        }

        private void Update()
        {
            if (Input.GetKeyDown(toggleKey))
            {
                if (IsOpen) Close();
                else Open();
                return;
            }

            if (!IsOpen) return;

            if (Input.GetKeyDown(cancelKey))
            {
                if (examineViewer != null && examineViewer.IsVisible)
                {
                    examineViewer.Hide();
                }
                else if (combineSourceSlot >= 0)
                {
                    combineSourceSlot = -1;
                    SetStatus(string.Empty);
                    RefreshDetails();
                }
                else
                {
                    Close();
                }
            }
        }

        public void Open()
        {
            if (IsOpen || inventory == null) return;

            IsOpen = true;
            previousTimeScale = Time.timeScale;
            previousCursorLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;

            if (pauseGame) Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            CaptureAndDisableBehaviours();
            SetCanvasVisible(true);
            EnsureSlotViews();
            SelectFirstOccupiedSlot();
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;

            IsOpen = false;
            combineSourceSlot = -1;
            if (examineViewer != null) examineViewer.Hide();
            SetCanvasVisible(false);

            if (pauseGame) Time.timeScale = previousTimeScale;
            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisible;
            RestoreBehaviours();
        }

        public void SelectSlot(int index)
        {
            InventoryEntry entry = inventory != null ? inventory.GetSlot(index) : null;
            if (entry == null || entry.IsEmpty) return;

            selectedSlot = index;
            Refresh();
            if (index >= 0 && index < slotViews.Count) slotViews[index].Focus();
        }

        public void UseSelected()
        {
            if (!HasSelectedEntry()) return;
            bool success = inventory.TryUseSlot(selectedSlot, itemUser);
            SetStatus(success ? "Item used." : "This item cannot be used here.");
        }

        public void EquipSelected()
        {
            if (!HasSelectedEntry()) return;
            bool success = inventory.TryEquipSlot(selectedSlot);
            SetStatus(success ? "Weapon equipped." : "This item cannot be equipped.");
        }

        public void ExamineSelected()
        {
            InventoryEntry entry = GetSelectedEntry();
            if (entry == null) return;

            bool shown = examineViewer != null && examineViewer.Show(entry.Item);
            SetStatus(shown ? "Drag to rotate. Use the mouse wheel to zoom." : "No examination model is assigned.");
        }

        public void CombineSelected()
        {
            if (!HasSelectedEntry()) return;

            if (combineSourceSlot < 0)
            {
                combineSourceSlot = selectedSlot;
                SetStatus("Select the second item, then press Combine again.");
                RefreshDetails();
                return;
            }

            if (combineSourceSlot == selectedSlot)
            {
                combineSourceSlot = -1;
                SetStatus("Combination cancelled.");
                RefreshDetails();
                return;
            }

            bool success = inventory.TryCombineSlots(combineSourceSlot, selectedSlot);
            combineSourceSlot = -1;
            SetStatus(success ? "Items combined." : "These items cannot be combined.");
            SelectFirstOccupiedSlot();
            Refresh();
        }

        public void DiscardSelected()
        {
            InventoryEntry entry = GetSelectedEntry();
            if (entry == null) return;

            bool success = inventory.TryDiscardSlot(selectedSlot, 1);
            SetStatus(success ? "Item discarded." : "This item cannot be discarded.");
            if (success) SelectFirstOccupiedSlot();
        }

        public void Refresh()
        {
            if (!IsOpen || inventory == null) return;
            EnsureSlotViews();

            for (int i = 0; i < slotViews.Count; i++)
            {
                slotViews[i].Bind(
                    i,
                    inventory.GetSlot(i),
                    i == selectedSlot,
                    i == inventory.EquippedSlotIndex,
                    SelectSlot);
            }

            RefreshDetails();
        }

        private void RefreshDetails()
        {
            InventoryEntry entry = GetSelectedEntry();
            bool occupied = entry != null;

            if (itemNameText != null) itemNameText.text = occupied ? entry.Item.DisplayName : "Empty";
            if (descriptionText != null) descriptionText.text = occupied ? entry.Item.GetRuntimeDescription(entry) : string.Empty;

            if (useButton != null) useButton.interactable = occupied && entry.Item.Category == ItemCategory.Consumable;
            if (equipButton != null) equipButton.interactable = occupied && entry.Item.Category == ItemCategory.Weapon;
            if (examineButton != null) examineButton.interactable = occupied && entry.Item.ExaminePrefab != null;
            if (combineButton != null) combineButton.interactable = occupied;
            if (discardButton != null) discardButton.interactable = occupied && entry.Item.CanDiscard;

            if (combineButton != null)
            {
                Text label = combineButton.GetComponentInChildren<Text>();
                if (label != null) label.text = combineSourceSlot >= 0 ? "Combine With" : "Combine";
            }
        }

        private InventoryEntry GetSelectedEntry()
        {
            if (inventory == null) return null;
            InventoryEntry entry = inventory.GetSlot(selectedSlot);
            return entry != null && !entry.IsEmpty ? entry : null;
        }

        private bool HasSelectedEntry()
        {
            return GetSelectedEntry() != null;
        }

        private void EnsureSlotViews()
        {
            if (inventory == null || slotContainer == null || slotPrefab == null) return;
            while (slotViews.Count < inventory.Capacity)
            {
                InventorySlotView view = Instantiate(slotPrefab, slotContainer);
                slotViews.Add(view);
            }
        }

        private void SelectFirstOccupiedSlot()
        {
            selectedSlot = -1;
            if (inventory == null) return;

            for (int i = 0; i < inventory.Capacity; i++)
            {
                InventoryEntry entry = inventory.GetSlot(i);
                if (entry != null && !entry.IsEmpty)
                {
                    selectedSlot = i;
                    if (i < slotViews.Count) slotViews[i].Focus();
                    return;
                }
            }
        }

        private void CaptureAndDisableBehaviours()
        {
            previousBehaviourStates.Clear();
            for (int i = 0; i < behavioursToDisable.Count; i++)
            {
                MonoBehaviour behaviour = behavioursToDisable[i];
                previousBehaviourStates.Add(behaviour != null && behaviour.enabled);
                if (behaviour != null && behaviour != this) behaviour.enabled = false;
            }
        }

        private void RestoreBehaviours()
        {
            for (int i = 0; i < behavioursToDisable.Count; i++)
            {
                if (behavioursToDisable[i] != null && i < previousBehaviourStates.Count)
                    behavioursToDisable[i].enabled = previousBehaviourStates[i];
            }
            previousBehaviourStates.Clear();
        }

        private void SetCanvasVisible(bool visible)
        {
            if (menuCanvas == null) return;
            menuCanvas.alpha = visible ? 1f : 0f;
            menuCanvas.interactable = visible;
            menuCanvas.blocksRaycasts = visible;
        }

        private void SetStatus(string message)
        {
            if (statusText != null) statusText.text = message;
        }
    }
}
