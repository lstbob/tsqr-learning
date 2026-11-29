Feature: Learning service access
  The gateway routes the learning requests to the Learning service and checks the sign-in.

  @e2e @api @REQ-1
  Scenario: A signed-in learner reaches the health check of the Learning service
    Given I am signed in as the admin
    When I send a GET request to "/api/learning/health"
    Then the response status is 200

  @e2e @api @REQ-2
  Scenario: A request without an access token is refused
    Given I am not signed in
    When I send a GET request to "/api/learning/decks"
    Then the response status is 401
