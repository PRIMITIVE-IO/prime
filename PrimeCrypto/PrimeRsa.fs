namespace PrimeCrypto

open System.Numerics
open Trace

/// Pure functional Miller-Rabin primality test, Pollard's Rho prime factorization,
/// and verified RSA encryption/decryption — with recursive trace depth (coin stacks),
/// full Prime AST trees for exploded function views, and live binary bit-math records.
module PrimeRsa =

    let rec gcd (a: bigint) (b: bigint) : bigint =
        if b = 0I then abs a
        else gcd b (a % b)

    /// Recursive binary modular exponentiation — emits real recursive call stack frames (coin stacks!)
    let rec modPowTraced (tr: Tracer) (baseVal: bigint) (expVal: bigint) (modulus: bigint) (emitSteps: bool) : bigint =
        let b0 = ((baseVal % modulus) + modulus) % modulus
        if not emitSteps then
            let rec fast acc b e =
                if e = 0I then acc
                else
                    let acc' = if (e &&& 1I) = 1I then (acc * b) % modulus else acc
                    fast acc' ((b * b) % modulus) (e >>> 1)
            fast 1I b0 expVal
        else
            tr.Call(
                "UTILITY", "modPow",
                sprintf "%O^%O mod %O" b0 expVal modulus, string expVal, toBits expVal,
                "mod_pow",
                Map.ofList [ "b", box (int b0); "e", box (int expVal); "m", box (int modulus) ],
                fun () ->
                    if expVal = 0I then
                        (1I, "1", "1", Map.ofList [ "res", box 1 ],
                         Some (mkBitOp "comp" "e" 0 "0" 0 "ret" 1 "e == 0 base case -> 1"))
                    elif (expVal &&& 1I) = 0I then
                        let half = modPowTraced tr b0 (expVal >>> 1) modulus true
                        let sq = (half * half) % modulus
                        (sq, string sq, toBits sq, Map.ofList [ "half", box (int half); "res", box (int sq) ],
                         Some (mkBitOp "mod" "half^2" (int (half * half)) "N" (int modulus) "sq" (int sq) (sprintf "%O^2 mod %O = %O" half modulus sq)))
                    else
                        let half = modPowTraced tr b0 (expVal >>> 1) modulus true
                        let sq = (half * half) % modulus
                        let res = (b0 * sq) % modulus
                        (res, string res, toBits res, Map.ofList [ "half", box (int half); "res", box (int res) ],
                         Some (mkBitOp "mult" "b" (int b0) "half^2" (int sq) "res" (int res) (sprintf "bit=1: %O * %O mod %O = %O" b0 sq modulus res)))
            )

    let modPow (baseVal: bigint) (expVal: bigint) (modulus: bigint) : bigint =
        let rec loop acc b e =
            if e = 0I then acc
            else
                let acc' = if (e &&& 1I) = 1I then (acc * b) % modulus else acc
                loop acc' ((b * b) % modulus) (e >>> 1)
        let b0 = ((baseVal % modulus) + modulus) % modulus
        loop 1I b0 expVal

    let private decompose (nMinus1: bigint) : int * bigint =
        let rec strip r d =
            if (d &&& 1I) = 0I then strip (r + 1) (d >>> 1)
            else (r, d)
        strip 0 nMinus1

    let private witnessLoop (n: bigint) (r: int) (x0: bigint) : bool * bigint list =
        let rec step i x trail =
            if i >= r - 1 then (false, List.rev trail)
            else
                let x' = (x * x) % n
                if x' = n - 1I then (true, List.rev (x' :: trail))
                elif x' = 1I then (false, List.rev (x' :: trail))
                else step (i + 1) x' (x' :: trail)
        step 0 x0 [ x0 ]

    let millerRabin (tr: Tracer) (n: bigint) (bases: bigint list) : bool =
        tr.Call(
            "UTILITY", "millerRabin",
            sprintf "n=%O" n, string n, toBits n,
            "miller_rabin",
            Map.ofList [ "n", box (int n); "phase", box "start" ],
            fun () ->
                if n < 2I then (false, "false", "0", Map.ofList [ "n", box (int n); "prime", box false ], None)
                elif n = 2I || n = 3I then (true, "true", "1", Map.ofList [ "n", box (int n); "prime", box true ], None)
                elif (n &&& 1I) = 0I then (false, "false", "0", Map.ofList [ "n", box (int n); "prime", box false ], None)
                else
                    let (r, d) =
                        tr.Call(
                            "UTILITY", "decompose",
                            sprintf "n-1=%O" (n - 1I), string (n - 1I), toBits (n - 1I),
                            "miller_rabin",
                            Map.ofList [ "n", box (int n); "nm1", box (int (n - 1I)) ],
                            fun () ->
                                let res = decompose (n - 1I)
                                (res, sprintf "2^%d*%O" (fst res) (snd res), toBits (snd res),
                                 Map.ofList [ "n", box (int n); "r", box (fst res); "d", box (int (snd res)) ],
                                 Some (mkBitOp "bitshift" "n-1" (int (n - 1I)) ">>r" (fst res) "d" (int (snd res)) (sprintf "Strip %d trailing 0-bits -> d=%O" (fst res) (snd res))))
                        )

                    let checkBase (idx: int) (a: bigint) =
                        if a >= n - 1I then true
                        else
                            // Trace full recursive coin stack on first base of p=61!
                            let deepTrace = (n = 61I && idx = 0)
                            let x =
                                if deepTrace then modPowTraced tr a d n true
                                else
                                    tr.Call(
                                        "UTILITY", "modPow",
                                        sprintf "%O^%O mod %O" a d n, sprintf "%O^%O" a d, toBits a,
                                        "miller_rabin",
                                        Map.ofList [ "n", box (int n); "a", box (int a); "d", box (int d) ],
                                        fun () ->
                                            let v = modPow a d n
                                            (v, string v, toBits v,
                                             Map.ofList [ "n", box (int n); "a", box (int a); "x", box (int v); "r", box r; "d", box (int d) ],
                                             Some (mkBitOp "mod" "a^d" (int a) "n" (int n) "x" (int v) (sprintf "%O^%O mod %O = %O" a d n v)))
                                    )
                            if x = 1I || x = n - 1I then true
                            else
                                tr.Call(
                                    "UTILITY", "witnessLoop",
                                    sprintf "x=%O r=%d" x r, string x, toBits x,
                                    "miller_rabin",
                                    Map.ofList [ "n", box (int n); "a", box (int a); "x", box (int x) ],
                                    fun () ->
                                        let (passed, trail) = witnessLoop n r x
                                        let lastVal = trail |> List.last |> int
                                        (passed, (if passed then "pass" else "witness"), (if passed then "1" else "0"),
                                         Map.ofList [
                                             "n", box (int n)
                                             "a", box (int a)
                                             "passed", box passed
                                             "trail", box (trail |> List.map int)
                                         ],
                                         Some (mkBitOp "comp" "x^2%n" lastVal "n-1" (int (n - 1I)) "pass" (if passed then 1 else 0) (sprintf "Square %O mod %O -> %d == %O?" x n lastVal (n - 1I))))
                                )

                    let isPrime = bases |> List.indexed |> List.forall (fun (i, a) -> checkBase i a)
                    (isPrime, (if isPrime then "PRIME" else "COMPOSITE"), (if isPrime then "1" else "0"),
                     Map.ofList [ "n", box (int n); "prime", box isPrime; "r", box r; "d", box (int d) ],
                     Some (mkBitOp "comp" "n" (int n) "witness" 0 "prime" (if isPrime then 1 else 0) (sprintf "n=%O certified %s" n (if isPrime then "PRIME" else "COMPOSITE"))))
        )

    let nextPrime (tr: Tracer) (cand: bigint) : bigint =
        let bases = [ 2I; 3I; 5I ]
        tr.Call(
            "UTILITY", "nextPrime",
            sprintf "cand=%O" cand, string cand, toBits cand,
            "prime_gen",
            Map.ofList [ "cand", box (int cand) ],
            fun () ->
                let c = if cand <= 2I then 2I elif (cand &&& 1I) = 0I then cand + 1I else cand
                let rec search k =
                    if millerRabin tr k bases then k
                    else search (k + 2I)
                let p = search c
                (p, string p, toBits p, Map.ofList [ "prime", box (int p) ],
                 Some (mkBitOp "add" "seed" (int cand) "step" (int (p - cand)) "prime" (int p) (sprintf "Found prime %O" p)))
        )

    let factorPollardRho (tr: Tracer) (n: bigint) : bigint * bigint * (int * int) list =
        tr.Call(
            "UTILITY", "factorRho",
            sprintf "N=%O" n, string n, toBits n,
            "factor_rho",
            Map.ofList [ "n", box (int n); "phase", box "search" ],
            fun () ->
                let f c x = (x * x + c) % n
                let rec trySeed c =
                    let rec walk x y steps =
                        let x' = f c x
                        let y' = f c (f c y)
                        let d = gcd (abs (x' - y')) n
                        let steps' = (int x', int y') :: steps
                        if d = 1I then walk x' y' steps'
                        elif d = n then trySeed (c + 1I)
                        else (d, n / d, List.rev steps')
                    walk 2I 2I [ (2, 2) ]
                let (p, q, cycle) = trySeed 1I
                let (pMin, qMax) = if p <= q then (p, q) else (q, p)
                ((pMin, qMax, cycle), sprintf "%O*%O" pMin qMax, toBits pMin,
                 Map.ofList [
                     "n", box (int n)
                     "p", box (int pMin)
                     "q", box (int qMax)
                     "steps", box cycle.Length
                     "cycle", box (cycle |> List.truncate 16 |> List.map (fun (x, y) -> [ x; y ]))
                 ],
                 Some (mkBitOp "mod" "|x-y|" (int pMin) "N" (int n) "gcd" (int pMin) (sprintf "Pollard cycle splits %O = %O * %O" n pMin qMax)))
        )

    let private extGcd (a: bigint) (b: bigint) : bigint * bigint * bigint =
        let rec loop r0 r1 s0 s1 t0 t1 =
            if r1 = 0I then (r0, s0, t0)
            else
                let q = r0 / r1
                loop r1 (r0 - q * r1) s1 (s0 - q * s1) t1 (t0 - q * t1)
        loop a b 1I 0I 0I 1I

    let modInverse (tr: Tracer) (a: bigint) (m: bigint) : bigint =
        tr.Call(
            "RSA", "modInverse",
            sprintf "%O^-1 mod %O" a m, string a, toBits a,
            "rsa_key",
            Map.ofList [ "e", box (int a); "phi", box (int m) ],
            fun () ->
                let (g, x, _) = extGcd a m
                if g <> 1I then failwithf "No modular inverse for %O mod %O" a m
                let inv = ((x % m) + m) % m
                (inv, string inv, toBits inv, Map.ofList [ "e", box (int a); "phi", box (int m); "d", box (int inv) ],
                 Some (mkBitOp "modinv" "e" (int a) "phi" (int m) "d" (int inv) (sprintf "%O * %O = 1 (mod %O)" a inv m)))
        )

    let smallestCoprime (tr: Tracer) (phi: bigint) : bigint =
        tr.Call(
            "RSA", "smallestCoprime",
            sprintf "phi=%O" phi, string phi, toBits phi,
            "rsa_key",
            Map.ofList [ "phi", box (int phi) ],
            fun () ->
                let rec find e =
                    if gcd e phi = 1I then e
                    else find (e + 2I)
                let e = find 17I
                (e, string e, toBits e, Map.ofList [ "phi", box (int phi); "e", box (int e) ],
                 Some (mkBitOp "comp" "gcd(e,phi)" 1 "1" 1 "e" (int e) (sprintf "gcd(%O, %O) = 1" e phi)))
        )

    type RsaKeyPair =
        { p: bigint; q: bigint; n: bigint; phi: bigint; e: bigint; d: bigint }

    let keygen (tr: Tracer) (pSeed: bigint) (qSeed: bigint) : RsaKeyPair =
        tr.Call(
            "RSA", "keygen",
            sprintf "seeds=(%O,%O)" pSeed qSeed, sprintf "%O,%O" pSeed qSeed, toBits pSeed,
            "rsa_key",
            Map.ofList [ "pSeed", box (int pSeed); "qSeed", box (int qSeed) ],
            fun () ->
                let p = nextPrime tr pSeed
                let q = nextPrime tr qSeed
                let n = p * q
                let phi = (p - 1I) * (q - 1I)
                let e = smallestCoprime tr phi
                let d = modInverse tr e phi
                let kp = { p = p; q = q; n = n; phi = phi; e = e; d = d }
                (kp, sprintf "N=%O e=%O" n e, toBits n,
                 Map.ofList [
                     "p", box (int p); "q", box (int q); "n", box (int n)
                     "phi", box (int phi); "e", box (int e); "d", box (int d)
                 ],
                 Some (mkBitOp "mult" "p" (int p) "q" (int q) "N" (int n) (sprintf "Trapdoor: %O * %O = %O" p q n)))
        )

    let encrypt (tr: Tracer) (m: bigint) (e: bigint) (n: bigint) : bigint =
        tr.Call(
            "RSA", "encrypt",
            sprintf "%O^%O mod %O" m e n, string m, toBits m,
            "rsa_encrypt",
            Map.ofList [ "m", box (int m); "e", box (int e); "n", box (int n) ],
            fun () ->
                // Emit real recursive modPow coin stack (e = 17 = 10001_2 -> 6 stacked coins!)
                let c = modPowTraced tr m e n true
                (c, string c, toBits c,
                 Map.ofList [ "m", box (int m); "e", box (int e); "n", box (int n); "c", box (int c) ],
                 Some (mkBitOp "mod" "106^17" (int m) "N" (int n) "c" (int c) (sprintf "Encrypt: %O^%O mod %O = %O" m e n c)))
        )

    let decrypt (tr: Tracer) (c: bigint) (d: bigint) (n: bigint) : bigint =
        tr.Call(
            "RSA", "decrypt",
            sprintf "%O^%O mod %O" c d n, string c, toBits c,
            "rsa_decrypt",
            Map.ofList [ "c", box (int c); "d", box (int d); "n", box (int n) ],
            fun () ->
                let m = modPow c d n
                (m, string m, toBits m,
                 Map.ofList [ "c", box (int c); "d", box (int d); "n", box (int n); "m", box (int m) ],
                 Some (mkBitOp "mod" "1696^2753" (int c) "N" (int n) "m" (int m) (sprintf "Decrypt: %O^%O mod %O = %O" c d n m)))
        )

    let runRsaScene () : SceneTrace =
        let tr = Tracer()
        let msg = 106I
        let pSeed = 60I
        let qSeed = 52I

        let kp =
            tr.Call(
                "CALLOBJ", "openExchange",
                sprintf "msg=%O" msg, string msg, toBits msg,
                "open_channel",
                Map.ofList [ "msg", box (int msg); "stage", box "setup" ],
                fun () ->
                    let keys = keygen tr pSeed qSeed
                    let cipher = encrypt tr msg keys.e keys.n
                    let recovered = decrypt tr cipher keys.d keys.n
                    if recovered <> msg then
                        failwithf "RSA round-trip mismatch: expected %O got %O" msg recovered

                    let (fp, fq, _) = factorPollardRho tr keys.n
                    let crackedPhi = (fp - 1I) * (fq - 1I)
                    let crackedD = modInverse tr keys.e crackedPhi
                    let evePlain = decrypt tr cipher crackedD keys.n
                    if evePlain <> msg then
                        failwithf "RSA factor attack failed: expected %O got %O" msg evePlain

                    (keys, sprintf "ok=%O crack=%O" recovered evePlain, toBits recovered,
                     Map.ofList [
                         "msg", box (int msg); "cipher", box (int cipher); "recovered", box (int recovered)
                         "crackedD", box (int crackedD); "evePlain", box (int evePlain)
                         "p", box (int keys.p); "q", box (int keys.q); "n", box (int keys.n)
                         "e", box (int keys.e); "d", box (int keys.d)
                     ],
                     Some (mkBitOp "comp" "m'" (int recovered) "m" (int msg) "ok" 1 "Verified m' == m == 106"))
            )

        // Authentic Prime AST expression trees for exploded function zoom!
        let astModPow =
            node "mp_cmp0" "comp" "e == 0?" "if e = 0 -> 1" [
                node "mp_lit1" "lit" "1" "base return" []
                node "mp_bit" "bitshift" "e &&& 1" "LSB parity + shift e>>1" [
                    node "mp_mod_even" "mod" "h*h % N" "even square mod N" [
                        node "mp_mul_sq" "mult" "h * h" "binary shift-add square" [
                            node "mp_rec1" "call" "modPow(e>>1)" "recursive stack frame" []
                        ]
                    ]
                    node "mp_mod_odd" "mod" "b*sq % N" "odd multiply mod N" [
                        node "mp_mul_b" "mult" "b * sq" "accumulate base b" []
                    ]
                ]
            ]

        let astMillerRabin =
            node "mr_dec" "call" "decompose(n-1)" "strip 2^r * d" [
                node "mr_sub" "sub" "n - 1" "61 - 1 = 60 (111100b)" []
                node "mr_pow" "call" "modPow(a,d,n)" "x = a^d mod n" [
                    node "mr_cmp" "comp" "x == 1 | n-1" "witness branch check" [
                        node "mr_pass" "lit" "PRIME" "non-witness pass" []
                        node "mr_loop" "call" "witnessLoop" "square x^2 mod n (r-1x)" [
                            node "mr_sq" "mod" "x*x % n" "modular squaring" []
                        ]
                    ]
                ]
            ]

        let astKeygen =
            node "kg_mul" "mult" "N = p * q" "61 * 53 = 3233" [
                node "kg_p" "call" "nextPrime(60)" "p = 61" []
                node "kg_q" "call" "nextPrime(52)" "q = 53" []
                node "kg_phi" "mult" "(p-1)*(q-1)" "phi = 3120" [
                    node "kg_sub1" "sub" "p - 1" "60" []
                    node "kg_sub2" "sub" "q - 1" "52" []
                    node "kg_inv" "modinv" "e^-1 mod phi" "d = 2753" []
                ]
            ]

        let astFactorRho =
            node "fr_loop" "comp" "gcd == 1?" "cycle collision check" [
                node "fr_step" "mod" "(x*x + 1) % N" "tortoise/hare step" [
                    node "fr_add" "add" "x^2 + 1" "binary carry add" [
                        node "fr_sq" "mult" "x * x" "square state" []
                    ]
                ]
                node "fr_sub" "sub" "|x - y|" "chord delta" []
                node "fr_gcd" "call" "gcd(|x-y|, N)" "extract factor 53" []
            ]

        let astSimple op lbl det = node "n0" op lbl det [ node "n1" "lit" "a" "operand" []; node "n2" "lit" "b" "operand" [] ]

        let modules : ModuleMeta list =
            [ { id = "CALLOBJ"; label = "CALLOBJ"
                nucleus =
                  [ { name = "msg"; value = "106"; bits = toBits 106I }
                    { name = "pSeed"; value = "60"; bits = toBits 60I }
                    { name = "qSeed"; value = "52"; bits = toBits 52I } ]
                functions =
                  [ { name = "openExchange"; privacy = "public"; parameters = [ "msg" ]
                      code = "let openExchange msg =\n  let kp = RSA.keygen 60I 52I\n  let c  = RSA.encrypt msg kp.e kp.n\n  let m' = RSA.decrypt c kp.d kp.n\n  let (p, q) = Utility.factorRho kp.n\n  m'"
                      ast = node "oe_root" "call" "RSA.keygen" "build keys + channel" [
                                node "oe_enc" "call" "RSA.encrypt" "c = 106^17 mod 3233" []
                                node "oe_dec" "call" "RSA.decrypt" "m = 1696^2753 mod 3233" []
                                node "oe_rho" "call" "UTILITY.factorRho" "split N -> 53 * 61" []
                            ] }
                    { name = "publishKey"; privacy = "public"; parameters = [ "n"; "e" ]
                      code = "let publishKey n e = (n, e)"
                      ast = astSimple "lit" "(N, e)" "public tuple" }
                    { name = "verify"; privacy = "private"; parameters = [ "m"; "m'" ]
                      code = "let private verify m m' = (m = m')"
                      ast = astSimple "comp" "m == m'" "bit-for-bit check" } ] }
              { id = "RSA"; label = "RSA"
                nucleus =
                  [ { name = "N"; value = string kp.n; bits = toBits kp.n }
                    { name = "phi"; value = string kp.phi; bits = toBits kp.phi }
                    { name = "e"; value = string kp.e; bits = toBits kp.e } ]
                functions =
                  [ { name = "keygen"; privacy = "public"; parameters = [ "pSeed"; "qSeed" ]
                      code = "let keygen pSeed qSeed =\n  let p = nextPrime pSeed\n  let q = nextPrime qSeed\n  let n = p * q\n  let phi = (p - 1I) * (q - 1I)\n  let e = smallestCoprime phi\n  let d = modInverse e phi\n  { p=p; q=q; n=n; phi=phi; e=e; d=d }"
                      ast = astKeygen }
                    { name = "encrypt"; privacy = "public"; parameters = [ "m"; "e"; "n" ]
                      code = "let encrypt m e n = modPow m e n"
                      ast = node "enc_call" "call" "UTILITY.modPow" "106^17 mod 3233" [ astModPow ] }
                    { name = "decrypt"; privacy = "public"; parameters = [ "c"; "d"; "n" ]
                      code = "let decrypt c d n = modPow c d n"
                      ast = node "dec_call" "call" "UTILITY.modPow" "1696^2753 mod 3233" [ astModPow ] }
                    { name = "smallestCoprime"; privacy = "private"; parameters = [ "phi" ]
                      code = "let rec find e =\n  if gcd e phi = 1I then e else find (e + 2I)"
                      ast = astSimple "comp" "gcd(e,phi)==1" "coprime scan" }
                    { name = "modInverse"; privacy = "private"; parameters = [ "e"; "phi" ]
                      code = "let modInverse a m =\n  let (_, x, _) = extGcd a m\n  ((x % m) + m) % m"
                      ast = node "mi_root" "modinv" "extGcd(e,phi)" "t - q * newT" [
                                node "mi_sub" "sub" "t - q*newT" "Bezout update" []
                                node "mi_mod" "mod" "(x % phi + phi) % phi" "normalize d" []
                            ] } ] }
              { id = "UTILITY"; label = "UTILITY"
                nucleus =
                  [ { name = "bases"; value = "[2,3,5]"; bits = "101101" }
                    { name = "p"; value = string kp.p; bits = toBits kp.p }
                    { name = "q"; value = string kp.q; bits = toBits kp.q } ]
                functions =
                  [ { name = "nextPrime"; privacy = "public"; parameters = [ "cand" ]
                      code = "let rec nextPrime cand =\n  if millerRabin cand [2I;3I;5I] then cand\n  else nextPrime (cand + 2I)"
                      ast = node "np_cmp" "comp" "isPrime?" "check candidate" [
                                node "np_mr" "call" "millerRabin" "run witness tests" []
                                node "np_add" "add" "cand + 2" "next odd" []
                            ] }
                    { name = "millerRabin"; privacy = "public"; parameters = [ "n"; "bases" ]
                      code = "let millerRabin n bases =\n  let (r, d) = decompose (n - 1I)\n  bases |> List.forall (checkWitness n r d)"
                      ast = astMillerRabin }
                    { name = "modPow"; privacy = "public"; parameters = [ "b"; "e"; "m" ]
                      code = "let rec modPow b e m =\n  if e = 0I then 1I\n  else let h = modPow b (e>>>1) m\n  let sq = (h * h) % m\n  if e &&& 1I = 1I then (b * sq) % m else sq"
                      ast = astModPow }
                    { name = "factorRho"; privacy = "public"; parameters = [ "N" ]
                      code = "let factorRho n =\n  let f x = (x * x + 1I) % n\n  // Tortoise & hare cycle -> gcd(|x-y|, n)"
                      ast = astFactorRho }
                    { name = "decompose"; privacy = "private"; parameters = [ "nm1" ]
                      code = "let rec strip r d =\n  if d &&& 1I = 0I then strip (r+1) (d>>>1) else (r, d)"
                      ast = node "dc_bit" "bitshift" "d &&& 1 == 0" "count trailing zeros" [
                                node "dc_add" "add" "r + 1" "increment power of 2" []
                            ] }
                    { name = "witnessLoop"; privacy = "private"; parameters = [ "x"; "n"; "r" ]
                      code = "let rec witnessLoop i x =\n  let x' = (x * x) % n\n  if x' = n - 1I then true else witnessLoop (i+1) x'"
                      ast = node "wl_mod" "mod" "(x * x) % n" "square witness" [
                                node "wl_cmp" "comp" "x' == n-1" "non-trivial root check" []
                            ] } ] } ]

        let edges =
            [ [ "MAIN"; "main"; "CALLOBJ"; "openExchange" ]
              [ "CALLOBJ"; "openExchange"; "RSA"; "keygen" ]
              [ "CALLOBJ"; "openExchange"; "RSA"; "encrypt" ]
              [ "CALLOBJ"; "openExchange"; "RSA"; "decrypt" ]
              [ "CALLOBJ"; "openExchange"; "UTILITY"; "factorRho" ]
              [ "RSA"; "keygen"; "UTILITY"; "nextPrime" ]
              [ "RSA"; "keygen"; "RSA"; "smallestCoprime" ]
              [ "RSA"; "keygen"; "RSA"; "modInverse" ]
              [ "RSA"; "encrypt"; "UTILITY"; "modPow" ]
              [ "RSA"; "decrypt"; "UTILITY"; "modPow" ]
              [ "UTILITY"; "nextPrime"; "UTILITY"; "millerRabin" ]
              [ "UTILITY"; "millerRabin"; "UTILITY"; "decompose" ]
              [ "UTILITY"; "millerRabin"; "UTILITY"; "modPow" ]
              [ "UTILITY"; "millerRabin"; "UTILITY"; "witnessLoop" ]
              [ "UTILITY"; "modPow"; "UTILITY"; "modPow" ] ] // recursive self-loop!

        let cipher = modPow msg kp.e kp.n
        { scene = "rsa"
          title = "PRIME 2.0 // F# MILLER-RABIN, RSA & FACTORING"
          language = "F#"
          entryLabel = "RSA_MAIN"
          modules = modules
          edges = edges
          events = tr.Events
          summary =
            Map.ofList [
                "p", box (int kp.p); "q", box (int kp.q); "n", box (int kp.n)
                "phi", box (int kp.phi); "e", box (int kp.e); "d", box (int kp.d)
                "msg", box (int msg); "cipher", box (int cipher); "recovered", box (int msg)
            ] }
