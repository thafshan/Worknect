import type { Metadata } from "next";
import type { ReactNode } from "react";
import "./globals.css";

export const metadata: Metadata = {
  title: "Worknect | Connecting Talent. Creating Opportunities.",
  description:
    "Discover meaningful job opportunities, connect with employers and move your career forward with Worknect.",
  applicationName: "Worknect",
};

export default function RootLayout({
  children,
}: Readonly<{
  children: ReactNode;
}>) {
  return (
    <html lang="en">
      <body>{children}</body>
    </html>
  );
}