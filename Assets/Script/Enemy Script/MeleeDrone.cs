using UnityEngine;

[CreateAssetMenu(fileName = "MeleeDrone", menuName = "Misato/Enemies/Melee Drone")]
public sealed class MeleeDrone : ScriptableObject
{
    public float patrolSpeed = 1f;
    public float groundCheckDistance = 0.7f;
    public float wallCheckDistance = 0.5f;
    public LayerMask groundLayer;
    public LayerMask wallLayer;
}
