# Requirements

- REQ-1 (ubiquitous): The Learning integration test suite shall run the Learning WebApi in memory against a PostgreSQL 16 container that has the schema of tsqr-deploy/infra/30-learning.sql.
- REQ-2 (ubiquitous): The Learning integration test suite shall use test names that contain the text Integration, so that the unit gate filter skips them.
- REQ-3 (event): When a signed-in learner creates a deck or a card, the Learning WebApi shall store the row with the community and owner of the token and return its id.
- REQ-4 (event): When a signed-in learner lists decks or the cards of a deck with a page size smaller than the number of rows, the Learning WebApi shall return one page with the total count of rows.
- REQ-5 (unwanted): If the row version of a card changed after the card was loaded, then the Learning WebApi shall return HTTP 409 and keep the stored card unchanged.
- REQ-6 (unwanted): If a valid token has no community_id claim, then the Learning WebApi shall return HTTP 403.
- REQ-7 (unwanted): If a valid token has a sub claim that is not a GUID, then the Learning WebApi shall return HTTP 403.
