export const STORAGE_USERS = 'appvendas_users';
export const STORAGE_SESSION = 'appvendas_session_usuario';

export interface StoredUser {
  id: string;
  usuario: string;
  senhaHash: string;
}

export interface UserPublic {
  id: string;
  usuario: string;
}
