using System;
using System.Collections.Generic;
using UnityEngine;

public class EnemyFollower : MonoBehaviour
{
    public bool isLeader = false;
    public EnemyFollower targetToFollow;
    public float moveSpeed = 180f;
    public float fixedZ = 60f;

    [Header("History Follow")]
    public int historySpacing = 30;
    public int maxHistory = 400;

    private Func<Vector3> leaderTargetGetter;
    private Func<float> speedGetter;

    private readonly List<Vector3> positionHistory = new();

    private bool holdPosition = false;
    private Vector3 holdPoint;

    private bool retreatMode = false;
    private Vector3 retreatDirection = Vector3.right;
    private float retreatSpeed = 240f;

    public void SetLeaderTargets(Func<Vector3> targetGetter, Func<float> moveSpeedGetter)
    {
        leaderTargetGetter = targetGetter;
        speedGetter = moveSpeedGetter;
    }

    public void ClearLeaderTargets()
    {
        leaderTargetGetter = null;
        speedGetter = null;
    }

    public Vector3 GetHistoryPoint(int index)
    {
        if (positionHistory.Count == 0)
            return transform.position;

        index = Mathf.Clamp(index, 0, positionHistory.Count - 1);
        return positionHistory[index];
    }

    public void EnterHold()
    {
        holdPosition = true;
        holdPoint = transform.position;
        holdPoint.z = fixedZ;
    }

    public void ExitHold()
    {
        holdPosition = false;
    }

    public void StartRetreat(Vector3 direction, float speed)
    {
        retreatMode = true;
        retreatDirection = direction.normalized;
        retreatSpeed = speed;

        holdPosition = false;
        targetToFollow = null;
        isLeader = false;
        ClearLeaderTargets();
    }

    void Update()
    {
        if (holdPosition)
        {
            transform.position = holdPoint;
        }
        else if (retreatMode)
        {
            transform.position += retreatDirection * retreatSpeed * Time.deltaTime;
        }
        else if (isLeader)
        {
            UpdateLeader();
        }
        else
        {
            UpdateFollower();
        }

        Vector3 pos = transform.position;
        pos.z = fixedZ;
        transform.position = pos;
    }

    void LateUpdate()
    {
        Vector3 pos = transform.position;
        pos.z = fixedZ;

        positionHistory.Insert(0, pos);

        if (positionHistory.Count > maxHistory)
            positionHistory.RemoveAt(positionHistory.Count - 1);
    }

    void UpdateLeader()
    {
        if (leaderTargetGetter == null) return;

        Vector3 target = leaderTargetGetter();
        target.z = fixedZ;

        float speed = speedGetter != null ? speedGetter() : moveSpeed;

        transform.position = Vector3.MoveTowards(
            transform.position,
            target,
            speed * Time.deltaTime
        );
    }

    void UpdateFollower()
    {
        if (targetToFollow == null) return;

        Vector3 targetPoint = targetToFollow.GetHistoryPoint(historySpacing);
        targetPoint.z = fixedZ;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPoint,
            moveSpeed * Time.deltaTime
        );
    }
}