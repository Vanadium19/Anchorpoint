using UnityEngine;
using Zenject;

namespace NpcBaseModule
{
    public sealed class DialogueCameraFocusInstaller : MonoInstaller
    {
        [SerializeField] private DialogueCameraFocus cameraFocus;

        public override void InstallBindings()
        {
            if (cameraFocus == null)
                return;

            Container.Bind<IDialogueCameraFocus>()
                .FromInstance(cameraFocus)
                .AsSingle();
        }
    }
}
