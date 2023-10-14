using System.Collections;

namespace Vector
{
    public class Idk : Monad
    {
        public override IEnumerator GraphicalError()
        {
            yield return null;
        }

        public override IEnumerator GraphicalSolve(params int[] values)
        {
            yield return null;
        }

        public override IEnumerator GraphicalReturn(params int[] values)
        {
            yield return null;
        }
    }
}