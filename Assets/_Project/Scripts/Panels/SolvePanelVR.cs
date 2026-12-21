using System;
using System.Collections.Generic;
using UnityEngine;

public class SolvePanelVR : MonoBehaviour
{
    public static event Action<bool, float, int> OnSolveAttempted;

    [SerializeField] private managerPanel panel;
    [SerializeField] private float bonusPoints = 50f;
    [SerializeField] private int bonusMoney = 10;

    private List<slotLetra> hiddenSlots = new List<slotLetra>();
    private int currentIndex;   // el hueco que toca ahora

    private void OnEnable()
    {
        hiddenSlots = panel.GetHiddenSlots();
        currentIndex = 0;
        LetrasElegir.OnLetraElegida += HandleLetter;
    }

    private void OnDisable()
    {
        LetrasElegir.OnLetraElegida -= HandleLetter;

        foreach (slotLetra slot in hiddenSlots)
            slot.DeleteGuess();   // no toca las ya reveladas
    }

    private void HandleLetter(char letter)
    {
        if (!char.IsLetter(letter) || currentIndex >= hiddenSlots.Count) return;

        slotLetra slot = hiddenSlots[currentIndex];
        slot.ShowGuessing(letter);

        if (!slot.CorrectGuess())
        {
            Debug.Log("Letra incorrecta: " + letter);
            OnSolveAttempted?.Invoke(false, 0f, 0);
            return;
        }

        currentIndex++;

        if (currentIndex >= hiddenSlots.Count)
        {
            foreach (slotLetra slotToReveal in hiddenSlots)
                slotToReveal.Revelar();
            OnSolveAttempted?.Invoke(true, bonusPoints, bonusMoney);
        }
    }

    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }
}