FROM node:22-slim
COPY stub.mjs /usr/local/bin/stub.mjs
COPY claude.mjs /usr/local/bin/claude
COPY codex.mjs /usr/local/bin/codex
COPY git.sh /usr/local/bin/git
RUN chmod +x /usr/local/bin/claude /usr/local/bin/codex /usr/local/bin/git \
 && useradd -m worker && mkdir /claude /codex /work && chown worker /claude /codex /work
USER worker
ENV CLAUDE_CONFIG_DIR=/claude CODEX_HOME=/codex
WORKDIR /work
