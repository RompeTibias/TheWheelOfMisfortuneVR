using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ItemPickUp : MonoBehaviour
{
    public static event Action<ShopItemData> OnPowerUpUsed;

    [SerializeField] private MeshFilter meshFilter;
    [SerializeField] private MeshRenderer meshRenderer;
    [SerializeField] private MeshCollider meshCollider;

    private ShopItemData itemData;
    private XRBaseInteractable interactable;

    private void Awake()
    {
        interactable = GetComponent<XRBaseInteractable>();
    }

    private void OnEnable()
    {
        if (interactable != null)
            interactable.activated.AddListener(HandleActivated);
    }

    private void OnDisable()
    {
        if (interactable != null)
            interactable.activated.RemoveListener(HandleActivated);
    }

    public void SetUp(ShopItemData data)
    {
        itemData = data;
        meshFilter.sharedMesh = data.MeshRing;
        meshRenderer.sharedMaterials = data.Materials;
        meshCollider.sharedMesh = meshFilter.sharedMesh;
    }

    private void HandleActivated(ActivateEventArgs args)
    {
        if (itemData == null) return;

        OnPowerUpUsed?.Invoke(itemData);
        Destroy(gameObject);
    }
}