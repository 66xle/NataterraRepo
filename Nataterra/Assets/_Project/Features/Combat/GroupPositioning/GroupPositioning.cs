using DrawXXL;
using System.Collections.Generic;
using UnityEngine;

public class GroupPositioning : MonoBehaviour
{
    public int MeleeSlots = 5;
    public int RangedSlots = 3;

    [SerializeField] float GroupSpacing = 10f;
    [SerializeField] float RowSpacing = 2f;
    [SerializeField] float SlotSpacing = 2f;

    public int BaseID = 100;

    Dictionary<int, Vector3> _positions = new();

    public Dictionary<int, Vector3> Positions => _positions;

    private void Awake()
    {
        GeneratePositions();
    }

    public void GeneratePositions()
    {
        _positions.Clear();

        GenerateRow(BaseID, MeleeSlots, 0);
        GenerateRow(BaseID + 10, RangedSlots, -RowSpacing);
    }

    private void GenerateRow(int startingId, int count, float depthOffset)
    {
        if (count <= 0)
            return;

        for (int i = 0; i < count; i++)
        {
            float horizontalOffset = (i - (count - 1) * 0.5f) * SlotSpacing;

            Vector3 localPosition = new Vector3(
                horizontalOffset,
                0f,
                depthOffset
            );

            _positions.Add(startingId + i, transform.TransformPoint(localPosition));
        }
    }

    public List<Vector3> GenerateRow(int count, bool isRanged)
    {
        if (count <= 0)
            return null;

        float depthOffset = isRanged ? -RowSpacing : 0;

        List<Vector3> positions = new();

        for (int i = 0; i < count; i++)
        {
            float horizontalOffset = (i - (count - 1) * 0.5f) * SlotSpacing;

            Vector3 localPosition = new Vector3(
                horizontalOffset,
                0f,
                depthOffset
            );

            positions.Add(transform.TransformPoint(localPosition));
        }

        return positions;
    }

    private void OnDrawGizmos()
    {
        if (Application.isPlaying) return;

        GeneratePositions();

        DrawBasics.PointList(new List<Vector3>(_positions.Values));
    }
}