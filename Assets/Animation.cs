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
        Lerp(1f);
        foreach (OnComplete onComp in onCompleteList)
            onComp();

    }

    public IEnumerator Animate(int startCD, int endCD) {
        if (endCD >= startCD) {
            for (int ii = startCD; ii < endCD; ii++) {
                Lerp((float)ii / (float)endCD);
                yield return null;
            }
            
            Complete();        
        }
        else {
            for (int ii = startCD; ii > endCD; ii--) {
                Lerp((float)ii / (float)endCD);
                yield return null;
            }

            Lerp(0f);

        }

    }

    /*
    IEnumerator Animate(List<IEnumerator> animList) {
        yield return null;

        bool isDone = true;
        foreach (IEnumerator e in animList) {
            e.MoveNext();
            if (e != null)
                isDone = false;
        }
        if (isDone)
            yield return null;

    }
    */

}
