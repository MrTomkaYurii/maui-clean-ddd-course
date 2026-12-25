CREATE TABLE Readers (
    Id    INTEGER PRIMARY KEY,
    Name  TEXT NOT NULL,
    Phone TEXT UNIQUE
);

CREATE TABLE Books (
    Id    INTEGER PRIMARY KEY,
    Title TEXT NOT NULL,
    Year  INTEGER NOT NULL CHECK (Year > 1450)
);

CREATE TABLE Authors (
    Id   INTEGER PRIMARY KEY,
    Name TEXT NOT NULL
);

CREATE TABLE BookAuthors (
    BookId   INTEGER NOT NULL REFERENCES Books (Id),
    AuthorId INTEGER NOT NULL REFERENCES Authors (Id),
    PRIMARY KEY (BookId, AuthorId)
);

CREATE TABLE Loans (
    Id         INTEGER PRIMARY KEY,
    BookId     INTEGER NOT NULL REFERENCES Books (Id),
    ReaderId   INTEGER NOT NULL REFERENCES Readers (Id),
    TakenOn    TEXT NOT NULL,
    ReturnedOn TEXT
);
