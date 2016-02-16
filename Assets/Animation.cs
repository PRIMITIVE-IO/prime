using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Animation {

    public delegate void Lerper(float lerp);
    public delegate void OnComplete();

    public List<Lerper> lerperList = new List<Lerper>();
    public List<OnComplete> onCompleteList = new List<OnComplete>();

    public void Lerp(float lerp) {
        foreach (Lerper lerper in lerperList)
            lerper(lerp);
    }

    public void Complete() {
        foreach (OnComplete onComp in onCompleteList)
            onComp();
    }

    public IEnumerator Animate(int startCD, int endCD) {
        // do animation forwards;
        for (int ii = startCD; ii < endCD; ii++) {
            Lerp((float)ii / (float)endCD);
            yield return null;
        }
        Lerp(1f);

        Complete();

    }

}
