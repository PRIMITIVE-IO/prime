using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public abstract class GraphicalController : Controller {

    public bool shown = true;

    public abstract IEnumerator GraphicalError();

    public abstract IEnumerator GraphicalSolve(params int[] values);

    public abstract IEnumerator GraphicalReturn(params int[] values);

    public abstract IEnumerator GraphicalInstantSolve();

    public abstract IEnumerator GraphicalInstantReturn();
  
}

