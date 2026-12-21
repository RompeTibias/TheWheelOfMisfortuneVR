using System;
using UnityEngine;

public class GameController : MonoBehaviour
{
    public enum GamePhase //cualquier fase del juego que queremos aislar y que no funcione otra se pueden mezclar si en algun momento queremos la tienda y la ruleta funcional para un panel
    {
        WaitingForSpin,
        ChoosingLetter,
        PlayerDecision,     // Elegir entre letra volver  a girar usar algo de la tienda a lo mejor dividir este en varios es mejor
        SolvingBoard,       // para cuando haya logica de resolver el panel
        RoundEnded          // una vez se acaba el panel salta a esto
    }


    public static event Action<GamePhase> OnPhaseChanged;
    public static event Action<float, float> OnPointsChanged;
    public static event Action<int> OnMoneyChanged;
    public static event Action<int> OnRoundChanged;
    public static event Action<ShopItemData> OnPowerUpEffectRequested;

    [Header("Scene Systems")]
    [SerializeField] private RuletaVRuno wheel;
    [SerializeField] private GameManager boardManager;
    [SerializeField] private ShopManager shopManager;
    [SerializeField] private DecisionPanelVR decisionPanel;
    [SerializeField] private SolvePanelVR solvePanel;
    [SerializeField] private Transform lettersContainer;

    [Header("stats")]
    [SerializeField] private GamePhase currentPhase = GamePhase.WaitingForSpin;
    [SerializeField] private float currentPoints;
    [SerializeField] private float targetPoints = 100f;
    [SerializeField] private int currentMoney = 10;
    [SerializeField] private int currentRound = 1;

    private LetrasElegir[] letterButtons = Array.Empty<LetrasElegir>();

    private void Awake()
    {
        if (lettersContainer != null)
            letterButtons = lettersContainer.GetComponentsInChildren<LetrasElegir>(true);
    }

    private void OnEnable()
    {
        RuletaVRuno.OnWheelStopped += HandleWheelStopped;
        LetrasElegir.OnLetraElegida += HandleLetterChosen;

        GameManager.OnLetterEvaluated += HandleLetterEvaluated;
        GameManager.OnSkillEconomyChanged += HandleSkillEconomyChanged;
        GameManager.OnTurnForceEnded += HandleTurnForceEnded;

        DecisionPanelVR.OnSpinAgainChosen += HandleSpinAgainChosen;
        DecisionPanelVR.OnSolveChosen += HandleSolveChosen;
        SolvePanelVR.OnSolveAttempted += HandleSolveAttempted;

        ItemPickUp.OnPowerUpUsed += HandlePowerUpUsed;
        ShopManager.OnMoneySpent += HandleMoneySpent;
    }

    private void OnDisable()
    {
        RuletaVRuno.OnWheelStopped -= HandleWheelStopped;
        LetrasElegir.OnLetraElegida -= HandleLetterChosen;

        GameManager.OnLetterEvaluated -= HandleLetterEvaluated;
        GameManager.OnSkillEconomyChanged -= HandleSkillEconomyChanged;
        GameManager.OnTurnForceEnded -= HandleTurnForceEnded;

        DecisionPanelVR.OnSpinAgainChosen -= HandleSpinAgainChosen;
        DecisionPanelVR.OnSolveChosen -= HandleSolveChosen;
        SolvePanelVR.OnSolveAttempted -= HandleSolveAttempted;

        ItemPickUp.OnPowerUpUsed -= HandlePowerUpUsed;
        ShopManager.OnMoneySpent -= HandleMoneySpent;
    }

    private void Start()
    {
        SyncAllSystems();
        ChangePhase(GamePhase.WaitingForSpin);//en un futuro cambiar si hy algo antes
    }



    private void HandleWheelStopped(int sliceIndex)
    {
        if (currentPhase != GamePhase.WaitingForSpin) return;

        ChangePhase(GamePhase.ChoosingLetter);

        if (boardManager != null)
            boardManager.StartSliceTurn(sliceIndex);
    }

    private void HandleLetterChosen(char chosenLetter)
    {
        if (currentPhase != GamePhase.ChoosingLetter) return;

        if (boardManager != null)
            boardManager.EvaluateLetter(chosenLetter);
    }

    private void HandleLetterEvaluated(char letter, int hits, float earnedPoints, int earnedMoney)
    {
        if (currentPhase != GamePhase.ChoosingLetter) return;

        if (hits > 0)
        {
            AddPoints(earnedPoints);
            AddMoney(earnedMoney);
            ChangePhase(GamePhase.PlayerDecision);
        }
        else
        {

            ChangePhase(GamePhase.WaitingForSpin);
        }
    }

    private void HandleTurnForceEnded()
    {
        ChangePhase(GamePhase.WaitingForSpin);
    }

    private void HandleSpinAgainChosen()
    {
        if (currentPhase != GamePhase.PlayerDecision) return;

        ChangePhase(GamePhase.WaitingForSpin);
    }

    private void HandlePowerUpUsed(ShopItemData powerUp)
    {
        if (currentPhase != GamePhase.PlayerDecision && currentPhase != GamePhase.WaitingForSpin)
            return;

        OnPowerUpEffectRequested?.Invoke(powerUp);


        if (currentPhase == GamePhase.PlayerDecision)
        {
            ChangePhase(GamePhase.WaitingForSpin);
        }
    }


    private void HandleSolveChosen()
    {
        if (currentPhase != GamePhase.PlayerDecision) return;

        ChangePhase(GamePhase.SolvingBoard);
    }

    private void HandleSolveAttempted(bool isCorrect, float bonusPoints, int bonusMoney)
    {
        if (currentPhase != GamePhase.SolvingBoard) return;

        if (boardManager != null)
            boardManager.CompleteBoardSolve(isCorrect);

        if (isCorrect)
        {
            AddPoints(bonusPoints);
            AddMoney(bonusMoney);
            ChangePhase(GamePhase.RoundEnded);
        }
        else
        {
            ChangePhase(GamePhase.WaitingForSpin);
        }
    }

    public void CancelSolveMode()
    {
        if (currentPhase != GamePhase.SolvingBoard) return;

        ChangePhase(GamePhase.PlayerDecision);
    }

    public void StartNextRound(float nextTargetPoints)
    {
        currentRound++;
        currentPoints = 0f;
        targetPoints = nextTargetPoints;

        SyncAllSystems();
        ChangePhase(GamePhase.WaitingForSpin);
    }

    private void HandleSkillEconomyChanged(float pointsDelta, int moneyDelta)
    {
        if (!Mathf.Approximately(pointsDelta, 0f))
            AddPoints(pointsDelta);

        if (moneyDelta != 0)
            AddMoney(moneyDelta);
    }

    private void HandleMoneySpent(int spentAmount)
    {
        currentMoney = Mathf.Max(0, currentMoney - spentAmount);
        SyncMoney();
    }

    private void AddPoints(float amount)
    {
        currentPoints = Mathf.Max(0f, currentPoints + amount);
        SyncPoints();
    }

    private void AddMoney(int amount)
    {
        currentMoney = Mathf.Max(0, currentMoney + amount);
        SyncMoney();
    }

    private void SyncAllSystems()
    {
        SyncPoints();
        SyncMoney();

        if (shopManager != null)
            shopManager.SetRound(currentRound);

        OnRoundChanged?.Invoke(currentRound);
    }

    private void SyncPoints()
    {
        if (boardManager != null)
            boardManager.SyncEconomy(currentPoints, targetPoints, currentMoney);

        OnPointsChanged?.Invoke(currentPoints, targetPoints);
    }

    private void SyncMoney()
    {
        if (shopManager != null)
            shopManager.SetMoney(currentMoney);

        if (boardManager != null)
            boardManager.SyncEconomy(currentPoints, targetPoints, currentMoney);

        OnMoneyChanged?.Invoke(currentMoney);
    }

    private void ChangePhase(GamePhase newPhase)
    {
        currentPhase = newPhase;

        if (wheel != null)
            wheel.SetSpinLocked(newPhase != GamePhase.WaitingForSpin);

        SetLettersInteractable(newPhase == GamePhase.ChoosingLetter || newPhase == GamePhase.SolvingBoard);

        if (decisionPanel != null)
            decisionPanel.SetVisible(newPhase == GamePhase.PlayerDecision);

        if (solvePanel != null)
            solvePanel.SetVisible(newPhase == GamePhase.SolvingBoard);

        OnPhaseChanged?.Invoke(currentPhase);
    }

    private void SetLettersInteractable(bool isInteractable)
    {
        for (int i = 0; i < letterButtons.Length; i++)
        {
            if (letterButtons[i] != null)
                letterButtons[i].SetInteractable(isInteractable);
        }
    }
}