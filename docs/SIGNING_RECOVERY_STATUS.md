# LEGACY_SIGNING_RECOVERY_CLOSED_BY_RELAUNCH

Owner selected a new app. No further key search. The legacy key was never recovered. Evidence below is historical only.

# Legacy identity · investigation closed without a match

com.midflow.ghostbubblehalloween. Owner reports no Play App Signing enrollment. The supplied Aptoide lead (1.0c, code 1, midflow, LTTRUNGB, 2019-12-18, RSA 2048) remains unverified against Google Play. Neither the name nor a public certificate can sign an update.

| Reference | Digest |
|---|---|
| Legacy lead SHA-1 | 5C:C3:C1:F7:90:D1:56:92:C5:43:FA:C3:55:2E:AF:21:40:81:A8:E6 |
| Legacy lead SHA-256 | A2:20:B2:DB:64:9A:4C:26:9E:61:34:ED:C0:EE:E1:9D:0E:F4:2F:4A:7E:A6:79:97:EB:CC:AF:5A:A5:B5:1D:07 |
| Internal APK SHA-256 certificate | 24b40ae56a7e510f0b0d3f6b5f9eab29c4cdc3b8012e7460fd3ef5d636a5f2bd |

Bounded, read-only name search, four project/backup roots, 232,771 files, four archive indexes and 3,954 Git object records. No candidate Git names. Four filesystem hits include an empty lock. Local Java metadata inspection found one PrivateKeyEntry each in a PKCS12 and a JKS, different aliases and both public certificates mismatched. Debug PKCS12 metadata showed a key entry without a visible cert under null-password inspection. The packaged QA signer also differs. No password guesses, extraction or test signing. Unindexed, renamed, encrypted or offline backups remain unknown.

Historical status at closure was BLOCKED_EXTERNAL. Compare both digests to a verified Play-distributed APK or App integrity. If enrolled, distinguish upload reset from app signing recovery. Only on a matching private entry, verify access locally, sign a disposable offline fixture, verify its signer, then rehearse an in-place upgrade on disposable data with a higher code. No keys in Git or evidence. [Signing guidance](https://developer.android.com/studio/publish/app-signing).
