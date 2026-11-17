#### OrderStatus
```
Draft --(Confirm)--> Confirmed --(Process)--> Processing --(Ship)--> Shipped --(Deliver)--> Delivered
   |                    |                      |                      |
   +----(Cancel)--------+----(Cancel)-----------+----------------------+
   (Cancel only from Confirmed/Processing; Delivered/Cancelled are terminal)
```
