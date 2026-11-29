Feature: Cards
  A card has a cue and an expected answer. A new card starts in box 1.

  @e2e @api @REQ-5
  Scenario: A learner adds a card to a deck
    Given I am signed in as the admin
    And I have a deck named "Spanish verbs"
    When I add a card with cue "hablar" and answer "to speak" to my deck
    Then the response status is 200
    And the response JSON has "id"
    When I list the cards of my deck
    Then the response status is 200
    And the response JSON "totalCount" is "1"
    And the deck card list contains my card in box 1

  @e2e @api @REQ-12
  Scenario: A card cannot join a deck that does not exist
    Given I am signed in as the admin
    When I send a POST request to "/api/learning/cards" with body:
      """
      { "deckId": 2147483647, "cue": "hablar", "expectedAnswer": "to speak" }
      """
    Then the response status is 404
    And the response JSON "code" is "DeckNotFound"
