// What the API returns after login / register / refresh (UserDto)
export type User = {
  username: string;
  token: string;
};

export type LoginCreds = {
  email: string;
  password: string;
};

export type RegisterCreds = {
  username: string;
  email: string;
  password: string;
  friendCode: string;
};
