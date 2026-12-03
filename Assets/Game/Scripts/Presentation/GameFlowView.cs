using System;
using BagManagementBattler.Flow;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace BagManagementBattler.Presentation
{
    /// <summary>
    /// Placeholder flow UI: a screen-space wave/lives line, result or run-end message and Continue/New run button,
    /// plus the Battle button in the world-space preparation canvas. shortcut: one view for all of it, split into
    /// HudView/ResultView/RunEndView and the preparation UI in M4.
    /// </summary>
    public sealed class GameFlowView : MonoBehaviour
    {
        private GameFlowController flow;
        private Text statusText;
        private Text messageText;
        private Text preparationGoldText;
        private Text continueLabel;
        private Button continueButton;
        private Button battleButton;

        public void Initialize(GameFlowController configuredFlow, RectTransform preparationCanvas, float buttonRowTop)
        {
            flow = configuredFlow != null ? configuredFlow : throw new ArgumentNullException(nameof(configuredFlow));
            if (preparationCanvas == null)
            {
                throw new ArgumentNullException(nameof(preparationCanvas));
            }

            Build(preparationCanvas, buttonRowTop);
            flow.PhaseChanged += Refresh;
            flow.Run.Changed += Refresh;
            flow.Wallet.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (flow != null)
            {
                flow.PhaseChanged -= Refresh;
                flow.Run.Changed -= Refresh;
                flow.Wallet.Changed -= Refresh;
            }
        }

        private void Refresh()
        {
            RunState run = flow.Run;
            statusText.text =
                $"Wave {Mathf.Min(run.WaveIndex + 1, run.WaveCount)}/{run.WaveCount}   Lives {run.Lives}   Best {run.BestWave}   Gold {flow.Wallet.Balance}";
            preparationGoldText.text = $"Gold {flow.Wallet.Balance}";
            switch (flow.Phase)
            {
                case GamePhase.Preparation:
                case GamePhase.Battle:
                    messageText.text = string.Empty;
                    break;
                case GamePhase.Result:
                    messageText.text = flow.LastResult == BattleResult.Won
                        ? "Wave cleared!"
                        : "Base destroyed. You lost a life.";
                    continueLabel.text = "Continue";
                    break;
                case GamePhase.RunEnd:
                    messageText.text = run.IsWon ? "Run won!" : "Out of lives. Run over.";
                    continueLabel.text = "New run";
                    break;
            }

            battleButton.gameObject.SetActive(flow.Phase == GamePhase.Preparation);
            continueButton.gameObject.SetActive(flow.Phase == GamePhase.Result || flow.Phase == GamePhase.RunEnd);
        }

        private void Build(RectTransform preparationCanvas, float buttonRowTop)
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
            continueButton = CreateButton("Flow Button", canvasObject.transform, font, new Vector2(0f, -180f), flow.Continue, out continueLabel);
            // Below the shop row, above the container (Design 1.3a); the shop's Reroll button sits on its right.
            battleButton = CreateButton("Battle Button", preparationCanvas, font, new Vector2(0f, buttonRowTop), flow.RequestBattle, out Text battleLabel);
            battleLabel.text = "Battle";
            // Left of the Battle button.
            preparationGoldText = CreateText("Gold", preparationCanvas, font, 48, new Vector2(-310f, buttonRowTop));
            preparationGoldText.rectTransform.sizeDelta = new Vector2(260f, 100f);
            preparationGoldText.color = new Color(0.95f, 0.8f, 0.3f);
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            Font font,
            Vector2 topOffset,
            UnityAction onClick,
            out Text label)
        {
            GameObject buttonObject = new GameObject(name, typeof(RectTransform));
            buttonObject.transform.SetParent(parent, false);
            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 1f);
            buttonRect.pivot = new Vector2(0.5f, 1f);
            buttonRect.anchoredPosition = topOffset;
            buttonRect.sizeDelta = new Vector2(320f, 100f);
            Image buttonImage = buttonObject.AddComponent<Image>();
            buttonImage.color = new Color(0.95f, 0.8f, 0.3f);
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            button.onClick.AddListener(onClick);
            label = CreateText("Label", buttonObject.transform, font, 48, Vector2.zero);
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            label.color = Color.black;
            return button;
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
