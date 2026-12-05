# Requirements

- REQ-1 (state): While a container starts from the tsqr-learning image without a --user option, the tsqr-learning image shall run its main process with a uid that is not 0.
- REQ-2 (event): When the tsqr-learning image starts alone without root, the tsqr-learning image shall answer 200 on its health endpoint.
- REQ-3 (ubiquitous): The tsqr-learning image shall keep the e2e suite of this repository passing.
