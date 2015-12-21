using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

#warning class extension is really funky and should ultimately change.
public abstract class GraphicalController : SemanticController {

    public abstract IEnumerator GraphicalSolve(params int[] values);

    public abstract IEnumerator GraphicalReturn(params int[] values);

    public bool shown = true;

}

