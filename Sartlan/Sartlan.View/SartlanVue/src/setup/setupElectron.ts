import { ipcMain, app } from "electron";
import path from "node:path";
import { IProject, IProjectChainLink } from "../shared/types";
import Database from "better-sqlite3";

const userDataFolder = "userData";
const sqliteDb = "translation-app.db";

export function setupElectron() {
  ipcMain.handle("create-database", () => {
    const userDataPath = app.getPath(userDataFolder);
    const dbPath = path.join(userDataPath, sqliteDb);
    const db = new Database(dbPath);

    db.exec(`
    -- Проекты
    CREATE TABLE IF NOT EXISTS projects (
      id TEXT PRIMARY KEY,
      title TEXT NOT NULL,
      system_prompt TEXT,
      glossary TEXT,
      created_at DATETIME NOT NULL,
      updated_at DATETIME NOT NULL
    );

    -- Звенья цепочки
    CREATE TABLE IF NOT EXISTS chain_links (
      id TEXT PRIMARY KEY,
      project_id TEXT NOT NULL,
      original TEXT,
      translate TEXT,
      status TEXT NOT NULL DEFAULT 'pending', -- pending, translating, completed, error
      order_index INTEGER NOT NULL,
      created_at DATETIME NOT NULL,
      updated_at DATETIME NOT NULL,
      time INTEGER,

      FOREIGN KEY (project_id) REFERENCES projects(id) ON DELETE CASCADE
    );

    -- Индексы для быстрого поиска
    CREATE INDEX IF NOT EXISTS idx_chain_links_project_id ON chain_links(project_id);
    CREATE INDEX IF NOT EXISTS idx_chain_links_status ON chain_links(status);
    CREATE INDEX IF NOT EXISTS idx_chain_links_order ON chain_links(project_id, order_index);

    -- Триггер для автоматического обновления updated_at
    CREATE TRIGGER IF NOT EXISTS update_projects_updated_at
    AFTER UPDATE ON projects
    BEGIN
      UPDATE projects SET updated_at = DATETIME('now')
      WHERE id = NEW.id;
    END;

    CREATE TRIGGER IF NOT EXISTS update_chain_links_updated_at
    AFTER UPDATE ON chain_links
    BEGIN
      UPDATE chain_links SET updated_at = DATETIME('now')
      WHERE id = NEW.id;
    END;
  `);

    return db;
  });

  ipcMain.handle("create-project", async (_, project: IProject) => {
    try {
      const userDataPath = app.getPath(userDataFolder);
      const dbPath = path.join(userDataPath, sqliteDb);
      const db = new Database(dbPath);

      const now = Date.now();

      const stmt = db.prepare(`
        INSERT INTO projects (id, title, system_prompt, glossary, created_at, updated_at)
        VALUES (?, ?, ?, ?, ?, ?)
      `);

      stmt.run(
        project.id,
        project.title,
        project.systemPrompt,
        project.glossary || null,
        project.createdAt ?? now,
        project.updatedAt ?? now
      );

      return;
    }
    catch (error) {
      throw error;
    }
  });

  ipcMain.handle("update-project", async (_, project: IProject) => {
    try {
      const userDataPath = app.getPath(userDataFolder);
      const dbPath = path.join(userDataPath, sqliteDb);
      const db = new Database(dbPath);

      const stmt = db.prepare(`
        UPDATE projects
        SET title = ?, system_prompt = ?, glossary = ?, updated_at = ?
        WHERE id = ?
      `);

      stmt.run(
        project.title,
        project.systemPrompt ?? null,
        project.glossary ?? null,
        Date.now(),
        project.id
      );

      return;
    }
    catch (error) {
      throw error;
    }
  });

  ipcMain.handle("get-projects", async () => {
    try {
      const userDataPath = app.getPath(userDataFolder);
      const dbPath = path.join(userDataPath, sqliteDb);
      const db = new Database(dbPath);

      const stmt = db.prepare(`
        SELECT * FROM projects
        ORDER BY created_at DESC
      `);

      const rows = stmt.all() as any[];

      // Конвертируем timestamp обратно в Date объекты
      const projects: IProject[] = rows.map(row => ({
        id: row.id,
        title: row.title,
        systemPrompt: row.system_prompt,
        glossary: row.glossary,
        createdAt: new Date(row.created_at),
        updatedAt: new Date(row.updated_at)
      }));

      return projects;
    }
    catch (error) {
      throw error;
    }
  });

  // В setupElectron функцию добавьте:
  ipcMain.handle("create-chain-link", async (_, chainLink: Omit<IProjectChainLink, "createdAt" | "updatedAt">) => {
    try {
      const userDataPath = app.getPath(userDataFolder);
      const dbPath = path.join(userDataPath, sqliteDb);
      const db = new Database(dbPath);

      const now = Date.now();

      const stmt = db.prepare(`
      INSERT INTO chain_links (id, project_id, original, translate, status, order_index, created_at, updated_at)
      VALUES (?, ?, ?, ?, ?, ?, ?, ?)
    `);

      stmt.run(
        chainLink.id,
        chainLink.projectId,
        chainLink.original || "",
        chainLink.translate || "",
        chainLink.status,
        chainLink.orderIndex,
        now,
        now
      );

      return {
        ...chainLink,
        createdAt: new Date(now),
        updatedAt: new Date(now)
      };
    }
    catch (error) {
      throw error;
    }
  });

  ipcMain.handle("update-chain-link", async (_, linkId: string, updates: Partial<Omit<IProjectChainLink, "id" | "projectId" | "createdAt" | "updatedAt">>) => {
    try {
      const userDataPath = app.getPath(userDataFolder);
      const dbPath = path.join(userDataPath, sqliteDb);
      const db = new Database(dbPath);

      const fields = [];
      const values = [];

      if (updates.original !== undefined) {
        fields.push("original = ?");
        values.push(updates.original);
      }
      if (updates.translate !== undefined) {
        fields.push("translate = ?");
        values.push(updates.translate);
      }
      if (updates.status !== undefined) {
        fields.push("status = ?");
        values.push(updates.status);
      }
      if (updates.orderIndex !== undefined) {
        fields.push("order_index = ?");
        values.push(updates.orderIndex);
      }
      if (updates.duration !== undefined) {
        fields.push("duration = ?");
        values.push(updates.duration);
      }

      fields.push("updated_at = ?");
      values.push(Date.now());
      values.push(linkId);

      const stmt = db.prepare(`
      UPDATE chain_links
      SET ${fields.join(", ")}
      WHERE id = ?
    `);

      stmt.run(...values);

      // Get updated record
      const selectStmt = db.prepare("SELECT * FROM chain_links WHERE id = ?");
      const row = selectStmt.get(linkId) as any;

      return {
        id: row.id,
        projectId: row.project_id,
        original: row.original,
        translate: row.translate,
        status: row.status,
        orderIndex: row.order_index,
        createdAt: new Date(row.created_at),
        updatedAt: new Date(row.updated_at)
      };
    }
    catch (error) {
      throw error;
    }
  });

  ipcMain.handle("get-chain-links-by-project", async (_, projectId: string) => {
    try {
      const userDataPath = app.getPath(userDataFolder);
      const dbPath = path.join(userDataPath, sqliteDb);
      const db = new Database(dbPath);

      const stmt = db.prepare(`
				SELECT * FROM chain_links
				WHERE project_id = ?
				ORDER BY order_index ASC
    `);

      const rows = stmt.all(projectId) as any[];

      return rows.map(row => ({
        id: row.id,
        projectId: row.project_id,
        original: row.original,
        translate: row.translate,
        status: row.status,
        orderIndex: row.order_index,
        createdAt: new Date(row.created_at),
        updatedAt: new Date(row.updated_at),
        duration: row.duration
      }));
    }
    catch (error) {
      throw error;
    }
  });

  ipcMain.handle("delete-chain-link", async (_, linkId: string) => {
    try {
      const userDataPath = app.getPath(userDataFolder);
      const dbPath = path.join(userDataPath, sqliteDb);
      const db = new Database(dbPath);

      const stmt = db.prepare("DELETE FROM chain_links WHERE id = ?");
      stmt.run(linkId);

      return;
    }
    catch (error) {
      throw error;
    }
  });

  ipcMain.handle("delete-chain-links-by-project", async (_, projectId: string) => {
    try {
      const userDataPath = app.getPath(userDataFolder);
      const dbPath = path.join(userDataPath, sqliteDb);
      const db = new Database(dbPath);

      const stmt = db.prepare("DELETE FROM chain_links WHERE project_id = ?");
      stmt.run(projectId);

      return;
    }
    catch (error) {
      throw error;
    }
  });
}
