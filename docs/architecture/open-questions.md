## Domain invariants during EF materialization

### Current approach
Domain entities also serve as EF persistence entities. Private parameterless constructors allow materialization without enforcing constructor invariants.

### Concern
Persisted entities can be materialized in an invalid state. Conversely, enforcing current business rules on reads may prevent retrieval of legitimate historical data.

### Considerations
- Database-level enforcement of enduring invariants.
- Distinguishing construction from rehydration.
- Separate persistence and domain representations.

### Revisit when
Domain behavior and order lifecycle complexity increase.