using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
[DisallowMultipleComponent]
public sealed class InspectorSample : MonoBehaviour
{
    public float speed = 2.25f;
    public Transform origin;
    public Collider obstacle;
    public GameObject[] friends;
    public Object model;
}
