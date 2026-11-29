Feature: Practice and recall
  A learner practises the due cards. The learner types an answer before the reveal,
  then records the result of the recall with a confidence.

  Background:
    Given I am signed in as the admin
    And I have a deck named "Spanish verbs"
    And my deck has a card with cue "hablar" and answer "to speak"

  @e2e @api @REQ-6
  Scenario: The practice queue lists the due card and hides the answer
    When I send a GET request to "/api/learning/practice/queue?limit=50"
    Then the response status is 200
    And the practice queue contains my card
    And the practice queue entry of my card has no expected answer

  @e2e @api @REQ-7
  Scenario: The learner sees the expected answer after a typed attempt
    When I reveal my card with the typed answer "speak"
    Then the response status is 200
    And the response JSON "expectedAnswer" is "to speak"

  @e2e @api @REQ-8
  Scenario: The learner cannot see the expected answer without a typed attempt
    When I reveal my card with the typed answer ""
    Then the response status is 400
    And the response JSON "code" is "AttemptRequired"

  @e2e @api @REQ-9
  Scenario: A correct review moves the card up and out of the queue
    When I record a correct review of my card with "High" confidence
    Then the response status is 200
    And the response JSON "box" is "2"
    When I send a GET request to "/api/learning/practice/queue?limit=50"
    Then the response status is 200
    And the practice queue does not contain my card

  @e2e @api @REQ-10
  Scenario: A wrong review keeps the card in box 1 and counts a lapse
    When I record a wrong review of my card with "Low" confidence
    Then the response status is 200
    And the response JSON "box" is "1"
    When I list the cards of my deck
    Then the response status is 200
    And the response JSON "items.0.lapseCount" is "1"

  @e2e @api @REQ-11
  Scenario: A card that is not due cannot be reviewed again
    Given I record a correct review of my card with "Medium" confidence
    When I record a correct review of my card with "Medium" confidence
    Then the response status is 400
    And the response JSON "code" is "CardNotDue"
