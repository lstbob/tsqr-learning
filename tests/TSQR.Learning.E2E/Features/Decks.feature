Feature: Decks
  A learner keeps cards in decks.

  @e2e @api @REQ-3
  Scenario: A learner lists the decks that the learner created
    Given I am signed in as the admin
    And I have a deck named "Spanish verbs"
    When I send a GET request to "/api/learning/decks"
    Then the response status is 200
    And the response lists my deck

  @e2e @api @REQ-4
  Scenario: A learner creates a deck and reads it again
    Given I am signed in as the admin
    When I create a deck named "Tool safety"
    Then the response status is 200
    And the response JSON has "id"
    When I open my deck
    Then the response status is 200
    And the response JSON "name" is my deck name
    And the response JSON "cardCount" is "0"
