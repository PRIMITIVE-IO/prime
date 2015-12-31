using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections;

public class Idk : Monad {

    public override IEnumerator GraphicalError() {
        yield return null;
    }

    public override IEnumerator GraphicalSolve(params int[] values) {
        yield return null;
    }

    public override IEnumerator GraphicalReturn(params int[] values) {
        yield return null;
    }

    public override IEnumerator GraphicalInstantSolve() {
        yield return null;
    }

    public override IEnumerator GraphicalInstantReturn() {
        yield return null;
    }
}
