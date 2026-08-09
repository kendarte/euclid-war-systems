using EuclidWar.Systems.Inventory;
using UnityEngine;

namespace EuclidWar.Systems.UI
{
    public class ItemExamineViewer : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Transform modelRoot;
        [SerializeField] private RectTransform interactionArea;
        [SerializeField] private float rotationSpeed = 140f;
        [SerializeField] private float zoomSpeed = 0.75f;
        [SerializeField] private Vector2 zoomRange = new Vector2(0.5f, 3f);

        private GameObject activeModel;
        private float zoom = 1f;

        public bool IsVisible { get { return panel != null && panel.activeSelf; } }

        private void Awake()
        {
            Hide();
        }

        private void Update()
        {
            if (!IsVisible || activeModel == null || !PointerInsideArea()) return;

            if (Input.GetMouseButton(0))
            {
                float horizontal = Input.GetAxis("Mouse X") * rotationSpeed * Time.unscaledDeltaTime;
                float vertical = Input.GetAxis("Mouse Y") * rotationSpeed * Time.unscaledDeltaTime;
                activeModel.transform.Rotate(Vector3.up, -horizontal, Space.World);
                activeModel.transform.Rotate(Vector3.right, vertical, Space.World);
            }

            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                zoom = Mathf.Clamp(zoom + scroll * zoomSpeed, zoomRange.x, zoomRange.y);
                activeModel.transform.localScale = Vector3.one * zoom;
            }
        }

        public bool Show(ItemDefinition item)
        {
            ClearModel();
            if (panel == null || modelRoot == null || item == null || item.ExaminePrefab == null) return false;

            activeModel = Instantiate(item.ExaminePrefab, modelRoot);
            activeModel.transform.localPosition = Vector3.zero;
            activeModel.transform.localRotation = Quaternion.identity;
            zoom = 1f;
            activeModel.transform.localScale = Vector3.one;
            panel.SetActive(true);
            return true;
        }

        public void Hide()
        {
            ClearModel();
            if (panel != null) panel.SetActive(false);
        }

        private bool PointerInsideArea()
        {
            return interactionArea == null || RectTransformUtility.RectangleContainsScreenPoint(interactionArea, Input.mousePosition);
        }

        private void ClearModel()
        {
            if (activeModel != null) Destroy(activeModel);
            activeModel = null;
        }
    }
}
