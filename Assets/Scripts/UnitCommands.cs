using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Added automatically by SelectionManager. Can also be added in the Inspector.
[DisallowMultipleComponent]
[RequireComponent(typeof(SelectionManager))]
public class UnitCommands : MonoBehaviour
{
    [SerializeField] private LayerMask groundLayer;
    [SerializeField, Min(0.1f)] private float navMeshSampleDistance = 2f;

    public bool IsAttackMovePending { get; private set; }
    private UnitMovement attackMoveUnit;
    private SelectionManager selection;

    private void Awake()
    {
        selection = GetComponent<SelectionManager>();
        if (groundLayer.value == 0)
            groundLayer = LayerMask.GetMask("Ground");
    }

    private void OnDisable()
    {
        CancelAttackMove();
    }

    private void Update()
    {
        UnitMovement unit = selection.SelectedSkeleton;
        if (!selection.SelectionEnabled || unit == null ||
            unit.CurrentState == UnitState.Dead || GameStateManager.Instance == null ||
            GameStateManager.Instance.CurrentState != GameState.Battle)
        {
            CancelAttackMove();
            return;
        }

        if (IsAttackMovePending && attackMoveUnit != unit)
            CancelAttackMove();

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            CancelAttackMove();
            return;
        }

        if (keyboard != null && keyboard.hKey.wasPressedThisFrame &&
            !IsPointerOverUI())
        {
            CancelAttackMove();
            HoldPosition();
            return;
        }
        if (keyboard != null && keyboard.sKey.wasPressedThisFrame &&
            !IsPointerOverUI())
        {
            Stop();
            return;
        }
        if (keyboard != null && keyboard.aKey.wasPressedThisFrame &&
            !IsPointerOverUI())
        {
            IsAttackMovePending = true;
            attackMoveUnit = unit;
        }

        if (mouse == null || IsPointerOverUI())
            return;

        if (mouse.rightButton.wasPressedThisFrame)
        {
            CancelAttackMove();
            if (TryGetEnemyUnderMouse(out UnitBehavior enemy))
                Attack(enemy);
            else if (TryGetDestination(out Vector3 destination, out Vector3 mouseWorldPosition))
                Move(destination, mouseWorldPosition);
        }
        else if (IsAttackMovePending && mouse.leftButton.wasPressedThisFrame &&
            TryGetDestination(out Vector3 destination, out Vector3 mouseWorldPosition))
        {
            AttackMove(destination, mouseWorldPosition);
            CancelAttackMove();
        }
    }

    // Public entry points for UI buttons or other command input.
    public void Move(Vector3 destination)
    {
        Move(destination, destination);
    }

    private void Move(Vector3 destination, Vector3 effectPosition)
    {
        if (IssueGroupMove(destination, false))
            CombatVFXManager.PlayMoveVFX(effectPosition);
    }

    public void AttackMove(Vector3 destination)
    {
        AttackMove(destination, destination);
    }

    private void AttackMove(Vector3 destination, Vector3 effectPosition)
    {
        if (IssueGroupMove(destination, true))
            CombatVFXManager.PlayAttackVFX(effectPosition);
    }

    private bool IssueGroupMove(Vector3 destination, bool attackMove)
    {
        int count = 0;
        float largestRadius = 0f;
        foreach (UnitMovement unit in selection.SelectedSkeletons)
        {
            if (!CanIssueDestinationCommand(unit))
                continue;
            count++;
            largestRadius = Mathf.Max(largestRadius, unit.NavigationRadius);
        }
        var group = count > 1 ? new UnitMovement.GroupMoveOrder(count, largestRadius) : null;
        bool issued = false;
        foreach (UnitMovement unit in selection.SelectedSkeletons)
            if (CanIssueDestinationCommand(unit))
                issued |= unit.MoveWithGroup(destination, attackMove, group);
        return issued;
    }
    public void Attack(UnitBehavior enemy)
    {
        bool issued = false;
        foreach (UnitMovement unit in selection.SelectedSkeletons)
            if (CanIssueDestinationCommand(unit))
                issued |= unit.AttackTarget(enemy);
        if (issued)
            CombatVFXManager.PlayAttackVFX(enemy.transform);
    }

    private bool TryGetEnemyUnderMouse(out UnitBehavior enemy)
    {
        enemy = null;
        if (Camera.main == null || Mouse.current == null)
            return false;
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit))
            return false;
        enemy = hit.collider.GetComponentInParent<UnitBehavior>();
        return enemy != null && enemy.Faction == Faction.Enemy &&
            enemy.CurrentState != UnitState.Dead && enemy.gameObject.activeInHierarchy;
    }
    private bool CanIssueDestinationCommand(UnitMovement unit)
    {
        return selection.SelectionEnabled && unit != null &&
            GameStateManager.Instance != null &&
            GameStateManager.Instance.CurrentState == GameState.Battle &&
            unit.CurrentState != UnitState.Dead &&
            unit.CurrentState != UnitState.Pregame &&
            unit.CurrentState != UnitState.Awakening && !unit.IsBeingKnockedBack;
    }
    public void HoldPosition()
    {
        CancelAttackMove();
        foreach (UnitMovement unit in selection.SelectedSkeletons)
            if (CanIssueDestinationCommand(unit))
                unit.HoldPosition();
    }

    public void Stop()
    {
        CancelAttackMove();
        foreach (UnitMovement unit in selection.SelectedSkeletons)
            if (CanIssueDestinationCommand(unit))
                unit.Stop();
    }
    private bool TryGetDestination(out Vector3 destination, out Vector3 mouseWorldPosition)
    {
        destination = default;
        mouseWorldPosition = default;
        if (Camera.main == null || Mouse.current == null)
            return false;

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity,
                groundLayer, QueryTriggerInteraction.Ignore))
            return false;

        // Show command feedback at the click, even when navigation snaps elsewhere.
        mouseWorldPosition = hit.point;

        if (!UnityEngine.AI.NavMesh.SamplePosition(hit.point,
                out UnityEngine.AI.NavMeshHit navHit, navMeshSampleDistance,
                UnityEngine.AI.NavMesh.AllAreas))
            return false;

        destination = navHit.position;
        return true;
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private void CancelAttackMove()
    {
        IsAttackMovePending = false;
        attackMoveUnit = null;
    }
}
