# The software center all grown up


```mermaid
flowchart LR
    resource0["accounts-payable"]
    resource1["bff"]
    resource2["bff-db"]
    resource3["catalog-db"]
    resource4["catalog"]
    resource5["critterwatch-db"]
    resource6["critterwatch"]
    resource7["frontend-installer"]
    resource8["frontend"]
    resource9["help-desk-bridge-db"]
    resource10["help-desk-bridge"]
    resource11["identity"]
    resource12["nats-streams"]
    resource13["nats"]
    resource14["people-db"]
    resource15["people"]
    resource16["postgres"]
    resource17["software"]
    resource18["vendors"]
    resource19["waiting"]
    resource1 --> resource2
    resource1 --> resource6
    resource1 --> resource8
    resource1 --> resource11
    resource1 --> resource12
    resource1 --> resource13
    resource1 --> resource15
    resource1 --> resource18
    resource2 --> resource16
    resource3 --> resource16
    resource4 --> resource3
    resource4 --> resource6
    resource4 --> resource12
    resource4 --> resource13
    resource5 --> resource16
    resource6 --> resource5
    resource7 --> resource8
    resource8 --> resource7
    resource9 --> resource16
    resource10 --> resource6
    resource10 --> resource9
    resource10 --> resource12
    resource10 --> resource13
    resource12 --> resource13
    resource14 --> resource16
    resource15 --> resource6
    resource15 --> resource11
    resource15 --> resource12
    resource15 --> resource13
    resource15 --> resource14
    resource17 --> resource16
    resource18 --> resource0
    resource18 --> resource6
    resource18 --> resource11
    resource18 --> resource12
    resource18 --> resource13
    resource18 --> resource17
    resource19 --> resource13
```