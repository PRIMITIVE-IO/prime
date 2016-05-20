using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public abstract class GraphicalController : MonoBehaviour {

    public bool shown = false;
    public int tally = 0;
    public SemanticController SC;

    public abstract IEnumerator GraphicalError();

    public abstract IEnumerator GraphicalSolve(params int[] values);

    public abstract IEnumerator GraphicalReturn(params int[] values);
  
}

