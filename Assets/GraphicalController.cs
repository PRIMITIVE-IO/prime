using System.Collections;
using Parser;
using UnityEngine;

public abstract class GraphicalController : MonoBehaviour
{
    public bool built;
    public int tally;
    public SemanticController SC;

    public abstract IEnumerator GraphicalError();

    public abstract IEnumerator GraphicalSolve(params int[] values);

    public abstract IEnumerator GraphicalReturn(params int[] values);
}