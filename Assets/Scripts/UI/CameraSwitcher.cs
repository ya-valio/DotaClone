using UnityEngine;
using UnityEngine.InputSystem;

public class CameraSwitcher : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Camera mapCamera;

    private bool mapCameraActive;

    private void Start()
    {
        SetCamera(false);
    }

    private void Update()
    {
        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            mapCameraActive = !mapCameraActive;

            SetCamera(mapCameraActive);
        }
    }

    private void SetCamera(bool map)
    {
        playerCamera.gameObject.SetActive(!map);
        mapCamera.gameObject.SetActive(map);
    }
}