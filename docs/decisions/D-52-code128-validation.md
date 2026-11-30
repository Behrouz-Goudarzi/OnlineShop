# D-52: Validate decoded Code 128 values at the application boundary

## Status
Accepted

## Decision
The catalog stores the decoded Code 128 payload, validates its printable ASCII range and length, and enforces global uniqueness. Scanner devices are responsible for validating the symbol checksum before transmitting decoded data.

## Context
Keyboard-wedge and browser scanner APIs normally provide decoded text rather than raw Code 128 codewords. The Code 128 checksum cannot be reconstructed from that text alone.

## Consequences
EAN-8 and EAN-13 checksums are validated by the domain. Code 128 input is constrained and unique, while the physical scanner's symbol verification remains hardware-dependent.
