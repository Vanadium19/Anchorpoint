using System;
using System.Collections.Generic;
using InputModule;
using UnityEngine;
using Zenject;

namespace NpcBaseModule
{
    public sealed class NpcDialoguePresenter : MonoBehaviour
    {
        [SerializeField] private NpcDialogueView view;
        [SerializeField] private DialogueCameraFocus cameraFocus;

        private IInputService _inputService;
        private IDialogueCameraFocus _cameraFocus;
        private Action<int> _answerSelected;
        private bool _isOpen;

        public bool IsOpen => _isOpen;

        [Inject]
        public void Construct(
            IInputService inputService,
            [InjectOptional] IDialogueCameraFocus sharedCameraFocus)
        {
            _inputService = inputService;
            _cameraFocus = cameraFocus != null ? cameraFocus : sharedCameraFocus;
        }

        private void Awake()
        {
            view ??= GetComponent<NpcDialogueView>();
            _cameraFocus ??= cameraFocus;

            if (view != null)
                view.AnswerClicked += OnAnswerClicked;

            view?.Hide();
        }

        private void OnDestroy()
        {
            if (view != null)
                view.AnswerClicked -= OnAnswerClicked;
        }

        public void Begin(FriendlyNpcView npcView, Action<int> answerSelected)
        {
            if (npcView == null)
                return;

            Begin(npcView.Transform, npcView.HeadPoint, answerSelected);
        }

        public void Begin(Transform npcTransform, Transform headPoint, Action<int> answerSelected)
        {
            _answerSelected = answerSelected;
            _isOpen = true;

            _inputService?.SetUIMode(true);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (headPoint != null)
                _cameraFocus?.Focus(headPoint);
            else if (npcTransform != null)
                _cameraFocus?.Focus(npcTransform.position + Vector3.up * 1.6f);

            view?.Show();
        }

        public void Render(
            string npcName,
            int relationshipLevel,
            string message,
            IReadOnlyList<NpcDialogueAnswer> answers,
            bool hasNextLine)
        {
            view?.Render(npcName, relationshipLevel, message, answers, hasNextLine);
        }

        public void RenderOptions(string npcName, string message, IReadOnlyList<string> options)
        {
            view?.RenderOptions(npcName, message, options);
        }

        public void Close()
        {
            _isOpen = false;
            _answerSelected = null;

            _cameraFocus?.Clear();
            view?.Hide();

            _inputService?.SetUIMode(false);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnAnswerClicked(int answerIndex) => _answerSelected?.Invoke(answerIndex);
    }
}
