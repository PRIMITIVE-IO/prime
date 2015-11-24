using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public abstract class GraphicalController : MonoBehaviour
{
    public abstract IEnumerator GraphicalSolve(SemanticController sem);
    public abstract IEnumerator GraphicalReturn(SemanticController sem);
}

