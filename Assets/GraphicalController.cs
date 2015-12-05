using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

#warning class extension is really funky and should ultimately change.
public abstract class GraphicalController : SemanticController {
    public List<GameObject> Waypoints = new List<GameObject>();

    public abstract IEnumerator GraphicalSolve(SemanticController sem);

    public abstract IEnumerator GraphicalReturn(SemanticController sem);

}

