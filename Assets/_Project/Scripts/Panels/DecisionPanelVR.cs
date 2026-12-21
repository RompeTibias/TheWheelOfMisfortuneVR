using System;
using UnityEngine;
public class DecisionPanelVR : MonoBehaviour
{
    public static event Action OnSpinAgainChosen;
    public static event Action OnSolveChosen;

    public void SpinAgain()
    {
        OnSpinAgainChosen?.Invoke();
    }

    public void Solve()
    {
        OnSolveChosen?.Invoke();
    }

    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }
}
