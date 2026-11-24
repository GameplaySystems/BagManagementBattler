using System;
using BagManagementBattler.Flow;
using UnityEngine;
using UnityEngine.UI;

namespace BagManagementBattler.Presentation
{
    /// <summary>
    /// Placeholder flow UI: wave/lives line, result or run-end message, and one button (Battle, Continue or
    /// New run). shortcut: one plain screen-space panel, split into HudView/ResultView/RunEndView and the
    /// world-space preparation UI in M2-3/M4.
    /// </summary>
    public sealed class GameFlowView : MonoBehaviour
    {
        private GameFlowController flow;
        private Text statusText;
        private Text messageText;
        private Text buttonLabel;
        private Button button;

        public void Initialize(GameFlowController configuredFlow)
        {
            flow = configuredFlow != null ? configuredFlow : throw new ArgumentNullException(nameof(configuredFlow));
            Build();
            flow.PhaseChanged += Refresh;
            flow.Run.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (flow != null)
            {
                flow.PhaseChanged -= Refresh;
                flow.Run.Changed -= Refresh;
            }
        }

        private void OnButtonClicked()
        {
            if (flow.Phase == GamePhase.Preparation)
            {
                flow.RequestBattle();
            }
            else
            {
                flow.Continue();
            }
        }

        private void Refresh()
        {
            RunState run = flow.Run;
            statusText.text =
                $"Wave {Mathf.Min(run.WaveIndex + 1, run.WaveCount)}/{run.WaveCount}   Lives {run.Lives}   Best {run.BestWave}";
            switch (flow.Phase)
            {
                case GamePhase.Preparation:
                    messageText.text = string.Empty;
                    buttonLabel.text = "Battle";
                    break;
                case GamePhase.Battle:
                    messageText.text = string.Empty;
                    break;
                case GamePhase.Result:
                    messageText.text = flow.LastResult == BattleResult.Won
                        ? "Wave cleared!"
                        : "Base destroyed. You lost a life.";
                    buttonLabel.text = "Continue";
                    break;
                case GamePhase.RunEnd:
                    messageText.text = run.IsWon ? "Run won!" : "Out of lives. Run over.";
                    buttonLabel.text = "New run";
                    break;
            }

            button.gameObject.SetActive(flow.Phase != GamePhase.Battle);
        }

        private void Build()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            GameObject canvasObject = new GameObject("Flow Canvas");
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1000f, 2000f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            statusText = CreateText("Status", canvasObject.transform, font, 40, new Vector2(0f, -40f));
            messageText = CreateText("Message", canvasObject.transform, font, 56, new Vector2(0f, -110f));

            GameObject buttonObject = new GameObject("Flow Button", typeof(RectTransform));
            buttonObject.transform.SetParent(canvasObject.transform, false);
            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 1f);
            buttonRect.pivot = new Vector2(0.5f, 1f);
            buttonRect.anchoredPosition = new Vector2(0f, -180f);
            buttonRect.sizeDelta = new Vector2(320f, 100f);
            Image buttonImage = buttonObject.AddComponent<Image>();
            buttonImage.color = new Color(0.95f, 0.8f, 0.3f);
            button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            button.onClick.AddListener(OnButtonClicked);
            buttonLabel = CreateText("Label", buttonObject.transform, font, 48, Vector2.zero);
            RectTransform labelRect = buttonLabel.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            buttonLabel.color = Color.black;
        }

        private static Text CreateText(string name, Transform parent, Font font, int size, Vector2 topOffset)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = topOffset;
            rect.sizeDelta = new Vector2(960f, 70f);
            Text text = textObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }
    }
}
