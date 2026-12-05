Feature: Learning service in the non-root image
  The Learning image runs as a non-root user and still serves its requests through the gateway.

  @e2e @api @REQ-2
  Scenario: The Learning service answers its health check while it runs as a non-root user
    Given I am signed in as the admin
    When I send a GET request to "/api/learning/health"
    Then the response status is 200

  @e2e @api @REQ-3
  Scenario: The gateway still refuses a Learning request without an access token
    Given I am not signed in
    When I send a GET request to "/api/learning/decks"
    Then the response status is 401
