using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARInteriorDesigner
{
    public class CatalogCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image cardBackground;
        [SerializeField] private Image selectionBorder;
        [SerializeField] private Image thumbnailImage;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI dimensionsText;
        [SerializeField] private TextMeshProUGUI styleText;

        private FurnitureCatalogItem _item;
        private Action<FurnitureCatalogItem> _onClick;

        private static readonly Color NormalBg = new Color(0.11f, 0.14f, 0.20f, 0.94f);
        private static readonly Color SelectedBg = new Color(0.13f, 0.22f, 0.30f, 0.98f);
        private static readonly Color SelectedBorderColor = new Color(0.06f, 0.73f, 0.51f, 1f);
        private static readonly Color NormalBorderColor = new Color(1f, 1f, 1f, 0.12f);

        public FurnitureCatalogItem Item => _item;

        public void Bind(FurnitureCatalogItem item, Action<FurnitureCatalogItem> onClick)
        {
            _item = item;
            _onClick = onClick;

            if (titleText != null) titleText.text = item.displayName;
            if (dimensionsText != null) dimensionsText.text = item.FormatDimensionsCm(1f);
            if (styleText != null) styleText.text = item.styleTag;
            if (thumbnailImage != null)
            {
                thumbnailImage.sprite = item.thumbnail;
                thumbnailImage.color = item.thumbnail != null ? Color.white : item.accentColor;
            }

            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => _onClick?.Invoke(_item));
            }

            SetSelected(false);
        }

        public void SetSelected(bool selected)
        {
            if (cardBackground != null)
                cardBackground.color = selected ? SelectedBg : NormalBg;
            if (selectionBorder != null)
                selectionBorder.color = selected ? SelectedBorderColor : NormalBorderColor;
        }
    }
}
