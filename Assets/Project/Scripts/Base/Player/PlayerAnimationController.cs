using UnityEngine;
using System;
using UnityEngine.Events;

public class PlayerAnimationController : MonoBehaviour
{
     public Animator player;
    public UnityAction<TypeAnimationAtivity> OnChangedStatusPlayer;
    private static readonly int MoveVisual = Animator.StringToHash("MoveVisual");
    private CombatBackgroundScroller backgroundScroller;
    private Vector3 previousPosition;
    private bool tracksMovement;

    private void OnEnable()
    {
        OnChangedStatusPlayer+=Status;
        
    }
    public void Status(TypeAnimationAtivity name)
    {
        if (player == null)
        {
            player = GetComponent<Animator>();
        }
        if (player == null) return;

        if (name != TypeAnimationAtivity.isIdel)
        {
            player.ResetTrigger(name.ToString());
            player.SetTrigger(name.ToString());
            player.SetBool("isIdel", false);
        }
        else
        {
            player.SetBool("isIdel", true);
        }
    }
    private void OnDisable()
    {
        OnChangedStatusPlayer-=Status;
    }

    private void Start()
    {
        if (player == null) player = GetComponent<Animator>();
        if (player == null || player.runtimeAnimatorController == null) return;
        tracksMovement = Array.Exists(player.parameters, parameter => parameter.nameHash == MoveVisual);
        if (!tracksMovement) return;
        backgroundScroller = FindFirstObjectByType<CombatBackgroundScroller>();
        previousPosition = transform.position;
    }

    private void Update()
    {
        if (!tracksMovement) return;
        Vector3 position = transform.position;
        bool moving = (position - previousPosition).sqrMagnitude > .0001f
            || backgroundScroller != null && backgroundScroller.IsActive;
        previousPosition = position;
        player.SetFloat(MoveVisual, moving ? 1f : 0f);
    }
    public void ActiveAnimation(TypeAnimationAtivity type)
    {
        OnChangedStatusPlayer?.Invoke(type);
    }

}
