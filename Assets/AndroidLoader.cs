using UnityEngine;
using System.Collections;

public static class AndroidLoader {

    public static string file = @"(public def main (CallObj.encrypt 106 (CallObj.e) (CallObj.pubkeyGen)) )


(obj CallObj
	(val pubkey 1)
	(val privkey 1)
	(val secLevel 3)

	(private def privkeyGen (RSA.inverse e pubkeyGen) )
	
	(private def decrypt [c,d,n]
	    (RSA.power c d n)
	)

	(private def p (Utility.primeGen 13))
	(private def q (Utility.primeGen 11))

	//takes an integer alongside public keys E and N and returns the encrypted integer
	(public def encrypt [message, e, n] 
		(RSA.power message e n) 
	)

	(public def pubkeyGen (* (- p 1) (- q 1)) )
	(public def e (Utility.smallestCoprimeTo pubkeyGen))
	
)

(obj RSA
	(public def power [a, b, n]
	    (comp b 0
        	()
	        1
	        (comp (% b 2) 0
	            ()
	            (% (Utility.exp (power a (Utility.quot b 2) n) 2) n)
	            (% 
	                (*  
				a 
	               		(Utility.exp 
					(power a 
						(Utility.quot 
							(- b 1) 
						2) 
					n) 
					2
				)
	                )
			n
	            )
	        )
	    )
	)
	//returns inverse of a mod n, assuming phi(n) is known
	(public def inverse [a,n]
	    (comp (inverseHelper 0 1 n a) 0
	        (+ (inverseHelper 0 1 n a) n)
	        (inverseHelper 0 1 n a)
	        (inverseHelper 0 1 n a)
	    )
	)
	(private def inverseHelper [t, newT, r, newR]
	    (comp newR 0
	        ()
	        t
	        (inverseHelper 
	            newT 
	            (- t (* newT (Utility.quot r newR)))
	            newR
	            (- r (* newR (Utility.quot r newR)))
	        )
	    )
	)
	
)

(obj Utility
	(public def smallestCoprimeTo [n] 
		(scHelper n (- n 1))	
	)

	(private def gcd [l, m]
		(comp m 0
			l
			l
			(gcd m (% l m))
		)
	)

	(private def scHelper [n, m] 
		(comp (gcd n m) 1
			()
			m
			(scHelper n (- m 1))
		)
	)

	(public def primeGen [n]
		(comp n 0
			()
			3
			(comp (millerRabin (rand n 100) 10) 1
				(primeGen (- n 1))
				(millerRabin (rand n 100) 10) 
				()
			)
		)
	)

	(private def randHelper [n, a, b, seed, max]
		(comp n 0
			()
			seed
			(% 
				(+ 
					(* a (randHelper (- n 1) a b seed max))
					b
				)
				max
			) 
		)
	)

	(private def rand [seed, max]
		(randHelper 3 23478 23894 seed max)
	)
	
	(public def exp [a, b]
		(comp b 0
			()
			1
			(* a (exp a (- b 1)))
		)
	)
	
	(public def quot [a, b]
		(comp a b
			0
			1
			(+ (quot (- a b) b) 1)
		)
	)
	
	(private def getR [nm1]
		(comp (% nm1 2) 0
			()
			(+ 1 (getR (quot nm1 2)))
			0
		)
	)
	(private def getD [nm1]
		(comp (% nm1 2) 0
			()
			(getD (quot nm1 2))
			nm1
		)
	)

	(private def witnessLoop [x, n, rm1]
		(comp rm1 0
			()
			1
			(comp (RSA.power x 2 n) 1
				(witnessLoop (RSA.power x 2 n) n (- rm1 1) )
				0
				(witnessLoop (RSA.power x 2 n) n (- rm1 1) )
			)
		)
	)


	//note: returns 0 if composite 1 if prime
	(public def millerRabin [n, k]
		(comp (RSA.power (rand 762 (- n 2)) (getD (- n 1)) n) (- n 1)
			(comp (RSA.power (rand 762 (- n 2)) (getD (- n 1)) n) 1
				1
				(witnessLoop (RSA.power (rand 762 (- n 2)) (getD (- n 1)) n) n (- (getR (- n 1)) 1))
				1
			)
			(witnessLoop (RSA.power (rand 762 (- n 2)) (getD (- n 1)) n) n (- (getR (- n 1)) 1))
			()
		)
	)

		
)";

}
