using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PanicKitchen.Menu.Data;

namespace PanicKitchen.Menu.Presentation
{
    public class TopItemView : MonoBehaviour
    {
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private Image avatarImage;

        public void Bind(TopPlayerDTO entry)
        {
            if (entry == null) return;
            if (rankText != null) rankText.text = entry.Rank.ToString();
            if (nameText != null) nameText.text = entry.Name;
            if (scoreText != null) scoreText.text = entry.Score.ToString();
        }
    }
}
