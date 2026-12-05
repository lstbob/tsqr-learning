Feature: Non-root runtime image
  The runtime stage of the Dockerfile sets a non-root user, so the image does not depend on the compose stack.

  @unit @REQ-1
  Scenario: The runtime stage sets the built-in app user right before the entry point
    Given the Dockerfile of the Learning service
    When I read the runtime stage
    Then the runtime stage has the instruction "USER $APP_UID" right before the ENTRYPOINT instruction

  @unit @REQ-1
  Scenario: The build stage does not set a user
    Given the Dockerfile of the Learning service
    When I read the build stage
    Then the build stage has no USER instruction
