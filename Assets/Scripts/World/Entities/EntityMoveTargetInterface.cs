using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public interface EntityMoveTargetInterface
{
    public Vector3 GetNextPos();
    public bool CanMove();

    public bool IsNavigable(Vector3Int pos);

    public NavigationType GetNavigationType();

    public float GetNativationHeight(Vector2Int pos);
}
