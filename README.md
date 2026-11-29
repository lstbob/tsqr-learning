# tsqr-learning

## What it is

`tsqr-learning` is the Learning bounded context (a part of the domain with its own model and language) of TownSquare (TSQR). Learning is a supporting subdomain. TownSquare is a digital toolkit for neighbourhoods.

The service is a .NET 10 service with Dapper, like `tsqr-soup-kitchen`. It is based on the practices in the book *Make It Stick: The Science of Successful Learning* by Peter C. Brown, Henry L. Roediger III and Mark A. McDaniel.

The first version covers the three keystone strategies from chapter 8 of the book. These are retrieval practice, spaced retrieval and interleaving. It also records a confidence rating for calibration. Calibration means how well a learner's confidence matches the results.

## The model

### Aggregates

- **Deck**: a named set of cards. One learner owns the deck. The owner is the token `sub`. Each deck belongs to one community.
- **Card**: a `Cue` (the prompt), an `ExpectedAnswer` and its Leitner state. The Leitner state holds `Box` (1 to 5), `DueAt`, `ReviewCount` and `LapseCount`.
- **Review**: an insert-only row for each review. It stores the given answer, the confidence (Low, Medium or High), whether the answer was right, and the box before and after the review.

The Leitner system (a flashcard system for spaced retrieval) sets the schedule of a card.

### Rules

1. A correct answer moves the card up one box. The maximum is box 5.
2. A wrong answer moves the card back to box 1. It also adds one lapse.
3. After a review, the next review is due 1, 2, 4, 8 or 16 days later, for box 1 to 5. The interval numbers are a design decision. The book does not give them.
4. A card cannot be reviewed before it is due.
5. A review needs a non-empty typed answer. The learner types an answer before the reveal. This is called generation before the reveal.

### Practice queue

The practice queue lists the due cards from all decks. Cards from different decks are mixed. This mixing is called interleaving. The queue never returns the answer. The reveal endpoint returns the answer only after the learner sends a typed attempt.

### Stats

The stats show the number of decks, cards, cards due now and reviews. They also show the accuracy (the share of right answers) for each confidence level. This shows calibration.

### Tenancy and ownership

Every read and write filters by the signed `community_id` claim and by the learner's `sub` claim. A learner sees only their own decks and cards. This version adds no new permission.

## Endpoints

Call each endpoint through the gateway with the prefix `/api/learning`. In the paths, `{id}` is the identifier (ID) of a deck or a card.

| Method | Path | Purpose |
|---|---|---|
| `GET` | `/decks` | List the learner's decks |
| `GET` | `/decks/{id}` | Read one deck |
| `POST` | `/decks` | Create a deck |
| `GET` | `/decks/{id}/cards` | List the cards in a deck |
| `POST` | `/cards` | Create a card |
| `GET` | `/practice/queue` | List the due cards, mixed across decks |
| `POST` | `/cards/{id}/reveal` | Return the answer after a typed attempt |
| `POST` | `/cards/{id}/reviews` | Record a review of a card |
| `GET` | `/stats` | Read the learning stats |

The health check is at `/api/health`.

## Run locally

Prerequisites: the .NET 10 SDK and PostgreSQL 16. A restore needs the `GITHUB_PACKAGES_TOKEN` environment variable, because the `TSQR.Common` packages come from GitHub Packages.

1. Build the solution: `dotnet build TSQR.Learning.sln`.
2. Run the tests: `dotnet test TSQR.Learning.sln`.
3. Create a local PostgreSQL database named `tsqr_learning`.
4. Run the schema script `tsqr-deploy/infra/30-learning.sql` on that database.
5. Start the service: `dotnet run --project src/TSQR.Learning.WebApi`. The service listens on port 5100.

To run the service with the other services, use the full stack in `tsqr-deploy` (`cd tsqr-deploy && ./up.sh`).

## Integration tests

The project `tests/TSQR.Learning.IntegrationTests` starts the WebApi in memory with a real PostgreSQL 16 container (Testcontainers). Docker must run on your computer.

- To run only the integration tests: `dotnet test --filter "FullyQualifiedName~Integration"`.
- To run only the unit tests: `dotnet test --filter "FullyQualifiedName!~Integration"`.

The fixture applies the schema in `tests/TSQR.Learning.IntegrationTests/Schema/30-learning.sql`. This file is a copy of `tsqr-deploy/infra/30-learning.sql`. If the schema in `tsqr-deploy` changes, update the copy. To use the script from a `tsqr-deploy` checkout, set the variable `TSQR_DEPLOY_INFRA_DIR` to its `infra` folder.

The service has no permission policy. The tests check the sign-in, the `community_id` claim, the `sub` claim and card ownership.

## End-to-end tests

The project `tests/TSQR.Learning.E2E` holds Reqnroll (Gherkin) scenarios. They call the Learning service through the gateway.

1. Start the stack with `tsqr-deploy/e2e/stack-up.sh`. The service runs from this checkout and the other services run from `develop`.
2. Export the `BISHOP_ENV` lines that the script prints.
3. Run the scenarios: `dotnet test tests/TSQR.Learning.E2E --filter Category=e2e`.
4. Stop the stack with `tsqr-deploy/e2e/stack-down.sh`.

The filter `Category!=e2e` skips these scenarios, so the unit test run does not need the stack. The tag `@known-defect` marks a scenario that fails because of a product defect.

## Not in this version

- Reflection, elaboration prompts, mnemonics and pretests.
- A separate Scheduling context. `Card` holds the prompt and its schedule together. Splitting them is a follow-up.
- Integration events. The service does not publish events to other services.

## Sources

- Brown, P. C., Roediger, H. L. III and McDaniel, M. A. (2014). *Make It Stick: The Science of Successful Learning*. Belknap Press of Harvard University Press.
- Chapter titles and page numbers: https://www.degruyterbrill.com/document/doi/10.4159/9780674419377-toc/html
- Keystone strategies, pages 201 to 207: https://cirl.etoncollege.com/?p=1136
- The Leitner interval numbers and the domain model of this service are not from the book.
