namespace PrimeCrypto

open System.Numerics
open Trace

/// Pure functional Miller-Rabin primality test, Pollard's Rho prime factorization,
/// and verified RSA encryption/decryption (rewriting Primestar's Program_RSA.txt).
module PrimeRsa =

    // ------------------------------------------------------------
    // Module 1: UTILITY (Miller-Rabin + Prime Gen + Factoring)
    // ------------------------------------------------------------

    let rec gcd (a: bigint) (b: bigint) : bigint =
        if b = 0I then abs a
        else gcd b (a % b)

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
                if n < 2I then (false, "false", "0", Map.ofList [ "n", box (int n); "prime", box false ])
                elif n = 2I || n = 3I then (true, "true", "1", Map.ofList [ "n", box (int n); "prime", box true ])
                elif (n &&& 1I) = 0I then (false, "false", "0", Map.ofList [ "n", box (int n); "prime", box false ])
                else
                    let (r, d) =
                        tr.Call(
                            "UTILITY", "decompose",
                            sprintf "n-1=%O" (n - 1I), sprintf "r,d" , toBits (n - 1I),
                            "miller_rabin",
                            Map.ofList [ "n", box (int n); "nm1", box (int (n - 1I)) ],
                            fun () ->
                                let res = decompose (n - 1I)
                                (res, sprintf "2^%d*%O" (fst res) (snd res), toBits (snd res),
                                 Map.ofList [ "n", box (int n); "r", box (fst res); "d", box (int (snd res)) ])
                        )

                    let checkBase (a: bigint) =
                        if a >= n - 1I then true
                        else
                            let x =
                                tr.Call(
                                    "UTILITY", "modPow",
                                    sprintf "%O^%O mod %O" a d n, sprintf "%O^%O" a d, toBits a,
                                    "miller_rabin",
                                    Map.ofList [ "n", box (int n); "a", box (int a); "d", box (int d) ],
                                    fun () ->
                                        let v = modPow a d n
                                        (v, string v, toBits v,
                                         Map.ofList [ "n", box (int n); "a", box (int a); "x", box (int v); "r", box r; "d", box (int d) ])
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
                                        (passed, (if passed then "pass" else "witness"), (if passed then "1" else "0"),
                                         Map.ofList [
                                             "n", box (int n)
                                             "a", box (int a)
                                             "passed", box passed
                                             "trail", box (trail |> List.map int)
                                         ])
                                )

                    let isPrime = bases |> List.forall checkBase
                    (isPrime, (if isPrime then "PRIME" else "COMPOSITE"), (if isPrime then "1" else "0"),
                     Map.ofList [ "n", box (int n); "prime", box isPrime; "r", box r; "d", box (int d) ])
        )

    let rec nextPrime (tr: Tracer) (cand: bigint) : bigint =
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
                (p, string p, toBits p, Map.ofList [ "prime", box (int p) ])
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
                 ])
        )

    // ------------------------------------------------------------
    // Module 2: RSA (KeyGen, Extended Euclid, Encrypt, Decrypt)
    // ------------------------------------------------------------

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
                (inv, string inv, toBits inv, Map.ofList [ "e", box (int a); "phi", box (int m); "d", box (int inv) ])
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
                (e, string e, toBits e, Map.ofList [ "phi", box (int phi); "e", box (int e) ])
        )

    type RsaKeyPair =
        { p: bigint
          q: bigint
          n: bigint
          phi: bigint
          e: bigint
          d: bigint }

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
                     "p", box (int p); "q", box (int q)
                     "n", box (int n); "phi", box (int phi)
                     "e", box (int e); "d", box (int d)
                 ])
        )

    let encrypt (tr: Tracer) (m: bigint) (e: bigint) (n: bigint) : bigint =
        tr.Call(
            "RSA", "encrypt",
            sprintf "%O^%O mod %O" m e n, string m, toBits m,
            "rsa_encrypt",
            Map.ofList [ "m", box (int m); "e", box (int e); "n", box (int n) ],
            fun () ->
                let c = modPow m e n
                (c, string c, toBits c,
                 Map.ofList [ "m", box (int m); "e", box (int e); "n", box (int n); "c", box (int c) ])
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
                 Map.ofList [ "c", box (int c); "d", box (int d); "n", box (int n); "m", box (int m) ])
        )

    // ------------------------------------------------------------
    // Module 3: CALLOBJ (Open Channel Exchange + Factorization Attack)
    // ------------------------------------------------------------

    let runRsaScene () : SceneTrace =
        let tr = Tracer()
        let msg = 106I // Preserving original Program_RSA.txt message 106!
        let pSeed = 60I // nextPrime -> 61
        let qSeed = 52I // nextPrime -> 53 (classic textbook N = 3233, phi = 3120, e = 17, d = 2753)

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

                    // Now demonstrate what happens if an attacker factors N in polynomial time
                    let (fp, fq, _) = factorPollardRho tr keys.n
                    let crackedPhi = (fp - 1I) * (fq - 1I)
                    let crackedD = modInverse tr keys.e crackedPhi
                    let evePlain = decrypt tr cipher crackedD keys.n
                    if evePlain <> msg then
                        failwithf "RSA factor attack failed: expected %O got %O" msg evePlain

                    (keys, sprintf "ok=%O crack=%O" recovered evePlain, toBits recovered,
                     Map.ofList [
                         "msg", box (int msg)
                         "cipher", box (int cipher)
                         "recovered", box (int recovered)
                         "crackedD", box (int crackedD)
                         "evePlain", box (int evePlain)
                         "p", box (int keys.p)
                         "q", box (int keys.q)
                         "n", box (int keys.n)
                         "e", box (int keys.e)
                         "d", box (int keys.d)
                     ])
            )

        let modules : ModuleMeta list =
            [ { id = "CALLOBJ"
                label = "CALLOBJ"
                nucleus =
                  [ { name = "msg"; value = "106"; bits = toBits 106I }
                    { name = "pSeed"; value = "60"; bits = toBits 60I }
                    { name = "qSeed"; value = "52"; bits = toBits 52I } ]
                functions =
                  [ { name = "openExchange"; privacy = "public"; parameters = [ "msg" ]
                      code = "let openExchange msg =\n  let kp = RSA.keygen 60I 52I\n  let c  = RSA.encrypt msg kp.e kp.n\n  let m' = RSA.decrypt c kp.d kp.n\n  let (p, q) = Utility.factorRho kp.n\n  m'" }
                    { name = "publishKey"; privacy = "public"; parameters = [ "n"; "e" ]
                      code = "let publishKey n e = (n, e)" }
                    { name = "verify"; privacy = "private"; parameters = [ "m"; "m'" ]
                      code = "let private verify m m' = (m = m')" } ] }
              { id = "RSA"
                label = "RSA"
                nucleus =
                  [ { name = "N"; value = string kp.n; bits = toBits kp.n }
                    { name = "phi"; value = string kp.phi; bits = toBits kp.phi }
                    { name = "e"; value = string kp.e; bits = toBits kp.e } ]
                functions =
                  [ { name = "keygen"; privacy = "public"; parameters = [ "pSeed"; "qSeed" ]
                      code = "let keygen pSeed qSeed =\n  let p = nextPrime pSeed\n  let q = nextPrime qSeed\n  let n = p * q\n  let phi = (p - 1I) * (q - 1I)\n  let e = smallestCoprime phi\n  let d = modInverse e phi\n  { p=p; q=q; n=n; phi=phi; e=e; d=d }" }
                    { name = "encrypt"; privacy = "public"; parameters = [ "m"; "e"; "n" ]
                      code = "let encrypt m e n = modPow m e n" }
                    { name = "decrypt"; privacy = "public"; parameters = [ "c"; "d"; "n" ]
                      code = "let decrypt c d n = modPow c d n" }
                    { name = "smallestCoprime"; privacy = "private"; parameters = [ "phi" ]
                      code = "let rec find e =\n  if gcd e phi = 1I then e else find (e + 2I)" }
                    { name = "modInverse"; privacy = "private"; parameters = [ "e"; "phi" ]
                      code = "let modInverse a m =\n  let (_, x, _) = extGcd a m\n  ((x % m) + m) % m" } ] }
              { id = "UTILITY"
                label = "UTILITY"
                nucleus =
                  [ { name = "bases"; value = "[2,3,5]"; bits = "101101" }
                    { name = "p"; value = string kp.p; bits = toBits kp.p }
                    { name = "q"; value = string kp.q; bits = toBits kp.q } ]
                functions =
                  [ { name = "nextPrime"; privacy = "public"; parameters = [ "cand" ]
                      code = "let rec nextPrime cand =\n  if millerRabin cand [2I;3I;5I] then cand\n  else nextPrime (cand + 2I)" }
                    { name = "millerRabin"; privacy = "public"; parameters = [ "n"; "bases" ]
                      code = "let millerRabin n bases =\n  let (r, d) = decompose (n - 1I)\n  bases |> List.forall (checkWitness n r d)" }
                    { name = "modPow"; privacy = "public"; parameters = [ "b"; "e"; "m" ]
                      code = "let rec modPow acc b e m =\n  if e = 0I then acc\n  else modPow (if e&&&1I=1I then acc*b%m else acc) (b*b%m) (e>>>1) m" }
                    { name = "factorRho"; privacy = "public"; parameters = [ "N" ]
                      code = "let factorRho n =\n  // Pollard's rho cycle detection\n  let f x = (x * x + 1I) % n\n  ..." }
                    { name = "decompose"; privacy = "private"; parameters = [ "nm1" ]
                      code = "let rec strip r d =\n  if d &&& 1I = 0I then strip (r+1) (d>>>1) else (r, d)" }
                    { name = "witnessLoop"; privacy = "private"; parameters = [ "x"; "n"; "r" ]
                      code = "let rec witnessLoop i x =\n  let x' = (x * x) % n\n  if x' = n - 1I then true else witnessLoop (i+1) x'" } ] } ]

        let edges =
            [ ("MAIN", "main", "CALLOBJ", "openExchange")
              ("CALLOBJ", "openExchange", "RSA", "keygen")
              ("CALLOBJ", "openExchange", "RSA", "encrypt")
              ("CALLOBJ", "openExchange", "RSA", "decrypt")
              ("CALLOBJ", "openExchange", "UTILITY", "factorRho")
              ("RSA", "keygen", "UTILITY", "nextPrime")
              ("RSA", "keygen", "RSA", "smallestCoprime")
              ("RSA", "keygen", "RSA", "modInverse")
              ("RSA", "encrypt", "UTILITY", "modPow")
              ("RSA", "decrypt", "UTILITY", "modPow")
              ("UTILITY", "nextPrime", "UTILITY", "millerRabin")
              ("UTILITY", "millerRabin", "UTILITY", "decompose")
              ("UTILITY", "millerRabin", "UTILITY", "modPow")
              ("UTILITY", "millerRabin", "UTILITY", "witnessLoop") ]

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
                "p", box (int kp.p)
                "q", box (int kp.q)
                "n", box (int kp.n)
                "phi", box (int kp.phi)
                "e", box (int kp.e)
                "d", box (int kp.d)
                "msg", box (int msg)
                "cipher", box (int cipher)
                "recovered", box (int msg)
            ] }
