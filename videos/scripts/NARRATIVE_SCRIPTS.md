# PRIME 2.0 — Vertical Explainer Video Narrative Scripts (John V4)

**Format:** 1080×1920 vertical (9:16), 30fps, H.264 High / AAC 48kHz (-16 LUFS loudnorm)  
**Voice:** ElevenLabs `JohnV4` (`7NoxJCAEPTXbnfIvyaF6`), `eleven_multilingual_v2`  
**Visual Style:** Unity Prime `TRON` aesthetic (`#001954` deep Tron blue, `FLYNN.OTF` / `FRAMD.TTF`, Eukaryotic radial membranes, 3-blade IOGC rotors, glowing `DataVec` bit packets) synchronized with live F# execution traces and cryptographic geometry.

---

## Episode 1: Prime Factoring & RSA (`01_prime_factoring_and_rsa.mp4`)

1. **[Hook]** Can a single algorithm break the lock protecting the internet? Right now, discussions around polynomial-time prime factorization have cryptographers on edge.
2. **[Legacy Review]** Years ago, we visualized RSA inside Prime using a functional language called Primestar—mapping objects as radial cells, with glowing data bits orbiting each function.
3. **[F# Rewrite]** We audited that original demo, fixed its math bugs, and rewrote the entire cryptographic stack in pure F Sharp—from Miller-Rabin primality to elliptic curves and lattices.
4. **[Miller-Rabin]** Watch the bits flow through Utility. Miller-Rabin decomposes each candidate, raises witness bases modulo N, and squares them around the ring to certify two primes: sixty-one and fifty-three.
5. **[Trapdoor]** Multiplying those primes into three thousand two hundred thirty-three takes a microsecond. That one-way trapdoor is the entire foundation of RSA.
6. **[Open Encryption]** To send a secret in the open, Alice raises message one hundred six to the public power seventeen modulo N, transmitting ciphertext sixteen ninety-six across an untrusted wire.
7. **[Decryption]** Eve sees the public key and the ciphertext. Only Bob holds private exponent d—which unwinds the modular orbit straight back to one hundred six.
8. **[Factoring Collapse]** Now watch what happens if factoring becomes fast. Pollard's Rho traces a cycle through the modulus, splits N back into fifty-three and sixty-one, and derives Bob's private key in milliseconds.
9. **[Outro]** If integer factorization ever falls into P, RSA falls with it. Next, we leave factoring behind—and step onto elliptic curves.

---

## Episode 2: Elliptic Curve Cryptography (`02_elliptic_curve_cryptography.mp4`)

1. **[Hook]** What if you could build a cryptographic lock that prime factorization cannot touch? Welcome to elliptic curve cryptography.
2. **[Architecture]** In our F Sharp rewrite, three radial modules power the whole system: finite Field arithmetic, the Curve group law, and ECDH open-channel exchange.
3. **[Tangent Doubling]** Unlike RSA, there are no prime factors to split. Instead, we add points geometrically. To double a point P, draw a tangent line to the curve, find where it hits again, and reflect across the x-axis.
4. **[Chord Addition]** To add two distinct points P and Q, draw a straight chord through both, mark the third intersection, and reflect it down. One geometric rule turns the curve into a closed group.
5. **[Finite Field]** Over a prime field modulo ninety-seven, that smooth curve shatters into a constellation of discrete points—yet the exact same F Sharp equations still hold.
6. **[Double-and-Add]** Now watch scalar multiplication. Alice chooses secret nineteen—binary one zero zero one one—and our recursive function doubles and adds generator G across the field to reach public point A.
7. **[Open Keys]** Bob does the same with secret twenty-seven to publish point B. Both public points travel completely in the open, right past Eve.
8. **[Shared Secret]** Alice multiplies Bob's point by nineteen. Bob multiplies Alice's point by twenty-seven. Because curve addition commutes, both land on the exact same secret point: eighty-seven, seventy.
9. **[Open Message]** From that shared point, they mask message one hundred six into ciphertext one thirty-six and transmit it in plain sight. Eve sees G, A, and B—but reversing those jumps is the discrete logarithm problem.
10. **[Outro]** Even if someone factors integers in polynomial time, elliptic curves stay standing. Next: how vector lattices defend against the quantum horizon.

---

## Episode 3: Factoring, Curves & Vector Lattices (`03_open_channel_security_and_lattices.mp4`)

1. **[Hook]** Three mathematical worlds compete to keep secrets safe in the open: prime factorization, elliptic curves, and high-dimensional vector lattices.
2. **[RSA vs. ECC]** When factoring rumors hit the internet, RSA is directly in the crosshairs—because splitting modulus N immediately reveals private key d. Elliptic curves use a different trapdoor, so classical factoring leaves them untouched.
3. **[Quantum Horizon]** But both RSA and elliptic curves share a deeper vulnerability: hidden periodicity. A large-scale quantum computer running Shor's algorithm could eventually break both.
4. **[Vector Lattice]** That is why modern cryptography—and even lattice factoring research—revolves around vector geometry. Picture a repeating grid of points spanned by two basis vectors.
5. **[Good vs. Bad Basis]** Any lattice has both a short, nearly orthogonal private basis and a long, wildly skewed public basis that generates the exact same points.
6. **[Gauss Reduction]** Watch our F Sharp Gauss reduction function step through the lattice. In two dimensions, projecting and subtracting vectors shrinks the skewed basis right down to the shortest vectors while preserving determinant thirteen.
7. **[High-Dimensional Hardness]** In two dimensions, vector reduction is fast. In a thousand dimensions, finding the shortest vector—or decoding a point shifted by tiny random noise—becomes astronomically hard, even for quantum computers.
8. **[LWE Open Channel]** In Learning With Errors, Alice hides her bit inside a lattice point plus small secret noise and sends ciphertext eighty-nine in the open. Only Bob's secret basis snaps the noisy point back to the true message.
9. **[Outro]** From Primestar to F Sharp, from prime factors to curves to vector lattices—seeing the math and the code move together shows how we send secrets safely in the open.
