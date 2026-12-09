using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static event Action<char, int, float, int> OnLetterEvaluated;
    public static event Action<float, int> OnSkillEconomyChanged;
    public static event Action OnTurnForceEnded;

    public float pointsActual;
    public float pointsNeeded;
    public float actualRound;
    public float moneyActual;

    [Serializable]
    private class Quesito
    {
        public QuesitoRuleta ficha;
        public float puntos = 1f;
        public GameObject indicador;
        public Renderer rendererSector;
        [Min(0)] public int indiceMaterial;
    }

    [SerializeField] private RuletaVRuno ruletaVRuno;
    [SerializeField] private managerPanel panel;
    [SerializeField] private Quesito[] quesitos = new Quesito[0];
    [SerializeField] private int moneyPerHit = 5;

    private int pendingSliceIndex = -1;
    private GameObject activeIndicator;

    private void Awake()
    {
        if (ruletaVRuno == null)
            ruletaVRuno = FindFirstObjectByType<RuletaVRuno>();
        if (panel == null)
            panel = GetComponent<managerPanel>();
        if (panel == null)
            panel = FindFirstObjectByType<managerPanel>();

        foreach (Quesito quesito in quesitos)
        {
            if (quesito?.indicador != null)
                quesito.indicador.SetActive(false);

            if (quesito?.ficha?.material == null || quesito.rendererSector == null)
                continue;

            Material[] materiales = quesito.rendererSector.sharedMaterials;
            if (quesito.indiceMaterial < 0 || quesito.indiceMaterial >= materiales.Length)
                continue;

            materiales[quesito.indiceMaterial] = quesito.ficha.material;
            quesito.rendererSector.sharedMaterials = materiales;
        }
    }

    private void OnEnable()
    {
        if (panel != null)
            panel.LetrasGestionadasPorTurno = true;
    }

    private void OnDisable()
    {
        if (panel != null)
            panel.LetrasGestionadasPorTurno = false;

        pendingSliceIndex = -1;
    }

    public void SyncEconomy(float currentPoints, float targetPoints, int currentMoney)
    {
        pointsActual = currentPoints;
        pointsNeeded = targetPoints;
        moneyActual = currentMoney;
    }

    public void StartSliceTurn(int sliceIndex)
    {
        if (ruletaVRuno != null)
            ruletaVRuno.IntentarTomarResultado(out _);

        pendingSliceIndex = sliceIndex;

        if (activeIndicator != null)
            activeIndicator.SetActive(false);
        activeIndicator = null;

        ExecuteSliceSkill(GetSlice(sliceIndex)?.ficha?.postGiro);
    }

    public void EvaluateLetter(char letter)
    {
        if (pendingSliceIndex < 0 || panel == null)
            return;

        int sliceIndex = pendingSliceIndex;
        pendingSliceIndex = -1;
        letter = char.ToUpperInvariant(letter);

        Quesito slice = GetSlice(sliceIndex);
        QuesitoRuleta sliceData = slice?.ficha;
        int hits = panel.Aciertos(letter);

        if (hits == 0)
        {
            ExecuteSliceSkill(sliceData?.fallo, letter, 0);
            OnLetterEvaluated?.Invoke(letter, 0, 0f, 0);
            return;
        }

        float earnedPoints = (slice?.puntos ?? 1f) * hits;
        int earnedMoney = moneyPerHit * hits;

        activeIndicator = slice?.indicador;
        if (activeIndicator != null)
            activeIndicator.SetActive(true);

        ExecuteSliceSkill(sliceData?.acierto, letter, hits);
        OnLetterEvaluated?.Invoke(letter, hits, earnedPoints, earnedMoney);
    }

    public void CompleteBoardSolve(bool isSolved)
    {
        if (!isSolved || pendingSliceIndex < 0)
            return;

        QuesitoRuleta sliceData = GetSlice(pendingSliceIndex)?.ficha;
        pendingSliceIndex = -1;
        ExecuteSliceSkill(sliceData?.resolver);
    }


    public void ForceEndTurn()
    {
        pendingSliceIndex = -1;
        OnTurnForceEnded?.Invoke();
    }

    private void ExecuteSliceSkill(HabilidadQuesito skill, char? letter = null, int hits = 0)
    {
        if (skill == null)
            return;

        float previousPoints = pointsActual;
        float previousMoney = moneyActual;

        skill.Ejecutar(this, letter, hits);

        float pointsDelta = pointsActual - previousPoints;
        int moneyDelta = Mathf.RoundToInt(moneyActual - previousMoney);

        if (!Mathf.Approximately(pointsDelta, 0f) || moneyDelta != 0)
            OnSkillEconomyChanged?.Invoke(pointsDelta, moneyDelta);
    }

    private Quesito GetSlice(int index)
    {
        return index >= 0 && index < quesitos.Length ? quesitos[index] : null;
    }
}