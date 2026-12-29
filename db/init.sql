-- Runs once, when the database volume is first created.
CREATE EXTENSION IF NOT EXISTS vector;

CREATE TABLE chunks (
    id          bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    source      text        NOT NULL,   -- file name, shown with the answer
    chunk_index int         NOT NULL,   -- position in the document
    text        text        NOT NULL,
    embedding   vector(768) NOT NULL,   -- must match the embedding model's size
    UNIQUE (source, chunk_index)
);
