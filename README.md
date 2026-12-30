# AI Engineering Lab

A .NET learning and portfolio monorepo for building context assembly,
retrieval, agents, tool protocols, memory, and multi-agent systems.

## Projects

1. [Context Assembler Engine](projects/01-context-assembler/)
2. Hybrid reranking retrieval stack
3. GraphRAG knowledge pipeline
4. Self-correcting agentic RAG
5. Durable agent state machine
6. Raw MCP tool server
7. Three-tier memory system
8. Typed multi-agent swarm
9. Trajectory eval CI gate
10. Inter-agent security proxy
11. Semantic cache + routing gateway
12. Public architecture teardown

Build the projects in numerical order. Project 12 is the final architecture
teardown and should synthesize the implementations, benchmarks, and lessons
from Projects 1–11 rather than be completed as a standalone project first.

The project roadmap is in [docs/project-roadmap.md](docs/project-roadmap.md).

## Shared architecture

The reusable foundation lives under [`src/`](src/). Runnable demonstrations and
portfolio projects live under [`projects/`](projects/).

Later projects should reference the shared .NET projects rather than copying
the assembler or model integrations.

## Current status

Project 1 is the first runnable project. It currently demonstrates dynamic
token budgeting and static provider orchestration. The remaining learning
tasks are tracked in [docs/project-roadmap.md](docs/project-roadmap.md).
