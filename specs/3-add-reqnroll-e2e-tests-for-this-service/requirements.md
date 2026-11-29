# Requirements

- REQ-1 (event): When a signed-in learner requests GET /api/learning/health through the gateway, the Learning service shall return status 200.
- REQ-2 (unwanted): If a request to a learning route through the gateway has no access token, then the Learning service shall return status 401.
- REQ-3 (event): When a signed-in learner lists decks, the Learning service shall return a page that contains the decks that the learner created.
- REQ-4 (event): When a signed-in learner creates a deck with a name, the Learning service shall return the id of the new deck and store the deck with that name and no cards.
- REQ-5 (event): When a signed-in learner adds a card with a cue and an expected answer to an own deck, the Learning service shall list the card in that deck in box 1.
- REQ-6 (event): When a signed-in learner requests the practice queue, the Learning service shall return the due cards of the learner without the expected answer.
- REQ-7 (event): When a signed-in learner sends a typed answer to reveal a card, the Learning service shall return the expected answer of the card.
- REQ-8 (unwanted): If a signed-in learner sends an empty typed answer to reveal a card, then the Learning service shall return status 400 with the code AttemptRequired.
- REQ-9 (event): When a signed-in learner records a correct review of a due card in box 1, the Learning service shall move the card to box 2 and remove the card from the practice queue.
- REQ-10 (event): When a signed-in learner records a wrong review of a due card in box 1, the Learning service shall keep the card in box 1 and count one lapse.
- REQ-11 (unwanted): If a signed-in learner records a review of a card that is not due, then the Learning service shall return status 400 with the code CardNotDue.
- REQ-12 (unwanted): If a signed-in learner adds a card to a deck that does not exist, then the Learning service shall return status 404 with the code DeckNotFound.
