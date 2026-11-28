# Primestar RSA Implementation Review

**Reviewed artifacts:**
- [`prime/Program_RSA.txt`](../Program_RSA.txt) (Liam Fox's original Primestar RSA demo)
- [`primestar/PrimeStar/PrimeStar.g4`](../../primestar/PrimeStar/PrimeStar.g4) (ANTLR4 grammar)
- [`primestar/PrimeStarTest/testprog.txt`](../../primestar/PrimeStarTest/testprog.txt) (early prototype)

---

## 1. Architectural Strengths of the Original Primestar Demo

The original Prime visualization mapped functional S-expressions cleanly onto a radial, Eukaryotic-cell-inspired Tron topology:

| Primestar Construct | Prime Visual Mapping |
| --- | --- |
| `(obj Name ...)` | Radial cell with center **Nucleus**, inner **Private Membrane**, outer **Public Membrane** |
| `(val id int)` | Nucleus data vector (`DataVec` of binary/trit cylinders) |
| `(private def ...)` | Inner-membrane rotor (`IOGC` 3-blade disc) |
| `(public def ...)` | Outer-membrane rotor exposed to cross-object conduits |
| `(public def main ...)` | Central execution ring & clock timeline (`ProgramSC` / `Breadcrumbs`) |
| `(comp a b lt eq gt)` | Three-way comparison branch machine (`CompGC`) |

This radial hierarchy made call depth, encapsulation (`private` vs. `public` membranes), and data movement (`DataVec` bit packets along circular & straight links) immediately legible.

---

## 2. Correctness Bugs Found in `Program_RSA.txt`

A line-by-line mathematical audit of `Program_RSA.txt` reveals **seven substantive defects**:

1. **Modulus $N$ vs. Totient $\phi(N)$ Confusion (`CallObj.pubkeyGen`, lines 2 & 24):**
   ```lisp
   (public def pubkeyGen (* (- p 1) (- q 1)) )
   (public def main (CallObj.encrypt 106 (CallObj.e) (CallObj.pubkeyGen)) )
   ```
   `pubkeyGen` computes Euler's totient $\phi(n) = (p-1)(q-1)$ rather than the RSA modulus $n = p \cdot q$, and `main` passes $\phi(n)$ as the modulus to `encrypt`. Encryption and decryption must operate modulo $n = p \cdot q$, while $e$ and $d$ satisfy $e \cdot d \equiv 1 \pmod{\phi(n)}$.

2. **`primeGen` Returns the Primality Flag Instead of the Prime (lines 98–108):**
   ```lisp
   (comp (millerRabin (rand n 100) 10) 1
       (primeGen (- n 1))
       (millerRabin (rand n 100) 10)
       ()
   )
   ```
   When `millerRabin` returns `1` (probable prime), the `eq` branch returns `(millerRabin ...)` — i.e., `1` — instead of the candidate integer itself! Consequently `p` and `q` evaluate to `1`, causing `(- p 1)` to be `0`.

3. **Broken Miller-Rabin Witness Loop (`Utility.witnessLoop` & `millerRabin`, lines 159–183):**
   - The round count parameter `k` is never used; only a single deterministic base `(rand 762 (- n 2))` is tested.
   - `millerRabin` enters `witnessLoop` when $a^d \equiv n - 1 \pmod n$ (which should *immediately pass* as a non-witness!) and returns `1` (prime) when $a^d < 1$ or $a^d > 1$ in the inner `comp`.
   - `witnessLoop` checks `(RSA.power x 2 n) == 1` (correctly rejecting non-trivial square roots of 1), **never checks `x == n - 1`**, and returns `1` (prime!) when `rm1` hits `0` — meaning composites that fail to hit `1` are falsely declared prime.
   - `rand` can return `0` or `1`, which are invalid Miller-Rabin bases (must be in $[2, n-2]$).

4. **`smallestCoprimeTo` Finds the *Largest* Coprime (lines 78–96):**
   `scHelper` starts at `m = n - 1` and decrements `(- m 1)`, returning the largest integer coprime to $\phi(n)$ (always $\phi(n)-1$) rather than a small standard exponent such as $e = 3, 5, 17,$ or $65537$.

5. **Exponential Redundant Recalculation (`RSA.inverse`, `RSA.power`, `millerRabin`):**
   Because `let` bindings were omitted in `Program_RSA.txt`, `(inverseHelper 0 1 n a)` is evaluated up to **3 times** per call, `(RSA.power (rand 762 (- n 2)) (getD (- n 1)) n)` is re-evaluated up to **4 times**, and `RSA.power` computes `(Utility.exp ... 2)` via repeated multiplication instead of squaring modulo `n` directly.

6. **Empty Lists `()` Violate Primestar's Own Runtime Constraints:**
   `Program.txt` explicitly warns: `WARNING: prime* does not currently accept empty lists.` Yet `Program_RSA.txt` uses `()` across 9 unreachable `comp` branches; hitting any of those branches triggers an `EmptyList` error in the Unity interpreter.

7. **Incomplete End-to-End Flow:**
   `CallObj.privkeyGen` and `CallObj.decrypt` are defined on the private membrane (and `privkeyGen` references `e` and `pubkeyGen` without invocation parentheses), and `main` never runs decryption or verifies round-trip recovery $M = (M^e \bmod n)^d \bmod n$.

---

## 3. Why Rewrite in F# for Prime 2.0

Extending Prime from Prime Factorization + RSA to **Elliptic Curve Cryptography (ECC)** and **Lattice/Vector Cryptography** exposes structural limits in Primestar's grammar (`PrimeStar.g4`):

- **Scalar-only type system:** `type : 'int'` supports only 32-bit signed integers — overflowing immediately during modular exponentiation and unable to represent elliptic curve points $(x, y) \cup \{\mathcal{O}\}$ or 2D/nD lattice vectors.
- **No algebraic data types or pattern matching:** Curve arithmetic requires explicit handling of the point at infinity (`Infinity | Point of bigint * bigint`).
- **No first-class records/tuples or arbitrary-precision `bigint`:** Cryptographic keys, signatures, and curve parameters require exact integer arithmetic without overflow.

**F#** preserves Prime's pure functional soul and maps 1-to-1 onto Prime's visual architecture while living natively inside the `.NET` ecosystem alongside Unity and PrimeStar:

| F# Construct | Prime Radial Tron Mapping |
| --- | --- |
| `module Name` | Eukaryotic Object cell (`FIELD`, `PRIME`, `RSA`, `CURVE`, `ECDH`, `LATTICE`) |
| Module `let` constants | Nucleus values (`DataVec` bit packets) |
| `let private fn ...` | Private Membrane rotors (inner arc) |
| `let fn ...` | Public Membrane rotors (outer arc) |
| `Entry.main` | Central execution clock ring & live breadcrumb trace |
| Discriminated unions & tuples | Structured glowing data packets traveling along conduits |

See [`PrimeCrypto/`](../PrimeCrypto/) for the complete, verified F# implementation and [`visualizer/`](../visualizer/) for the synchronized Tron radial + geometric visualizer.
