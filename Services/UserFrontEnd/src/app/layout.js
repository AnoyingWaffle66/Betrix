import './globals.css'
import { AuthWrap } from "./AuthWrap"
import Header from "./components/header"

export default function Layout({ children }) {
  return (
    <html lang="en">
      <body className="bg-neuBlack">
        <Header />
        <main>
          <AuthWrap>
            {children}
          </AuthWrap>
        </main>
      </body>
    </html>
  );
}